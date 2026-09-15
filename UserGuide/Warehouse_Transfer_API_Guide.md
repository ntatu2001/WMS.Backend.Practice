# API: Điều chuyển kho liên kho (Warehouse Transfer) — Hướng dẫn Backend triển khai

> Tài liệu này mô tả domain model và các endpoint **mới** cần Backend (`WMS.Practice.APIs`) triển khai để hỗ trợ tính năng **Điều chuyển kho giữa 2 kho khác nhau** (Warehouse A → Warehouse B) trên Frontend.
>
> Đọc kèm:
> - [`API_Guide_For_Frontend.md`](./API_Guide_For_Frontend.md) — quy ước chung: base URL, error envelope (`{ code, message, detail }`, luôn trả HTTP 400 khi lỗi), enum serialize dạng string.
> - [`MoveMaterialSubLot_API.md`](./MoveMaterialSubLot_API.md) — API **di dời nội bộ cùng 1 kho** (Location → Location) dùng cho thao tác kéo-thả ở Sơ đồ kho. Tính năng ở tài liệu này **không thay thế** API đó — xem mục 2 để phân biệt rõ phạm vi.
> - [`Role_Authorization_Requirements.md`](./Role_Authorization_Requirements.md) — 3 role hệ thống `Admin`/`Manager`/`Staff`.
> - [`Realtime_Overview_SignalR_Guide.md`](./Realtime_Overview_SignalR_Guide.md) — nếu Backend đã triển khai `IOverviewNotifier`, cần bắn thêm tín hiệu khi Transfer thay đổi (xem mục 8).
>
> Ghi chú thú vị: enum `TransactionType` trong `API_Guide_For_Frontend.md` mục 4 đã có sẵn giá trị **`Transfer`** từ trước — domain hình như đã dự trù cho tính năng này nhưng chưa có controller/entity nào hiện thực hoá. Tài liệu này đề xuất cách hiện thực hoá cụ thể.

---

## 1. Bối cảnh & mục tiêu

Hiện tại hàng hoá trong kho chỉ di chuyển qua 2 nghiệp vụ:
- **Nhập kho (Receipt)**: Nhà cung cấp → 1 kho.
- **Xuất kho (Issue)**: 1 kho → Khách hàng.

Không có nghiệp vụ **kho A → kho B** khi cần điều phối lại hàng tồn giữa các kho vật lý (ví dụ kho HCM sắp hết hàng X, kho HN đang dư) mà không phát sinh mua/bán.

**Mục tiêu của tài liệu**: định nghĩa domain model, state machine, và API cho Backend để FE xây màn hình "Điều chuyển kho" (tạo phiếu, theo dõi, xác nhận nhận hàng), tương tự cách Nhập kho/Xuất kho đang hoạt động.

## 2. Phân biệt với `MoveMaterialSubLot` (quan trọng)

| | `MoveMaterialSubLot` (đã có) | Warehouse Transfer (tài liệu này) |
|---|---|---|
| Phạm vi | Location → Location, **cùng 1 warehouse** | Warehouse A → Warehouse B (2 kho khác nhau) |
| Cách gọi | 1 API, không có "chứng từ" | 1 phiếu (header) + nhiều dòng (entries), có mã phiếu để đối soát |
| Độ trễ | Tức thời (1 bước) | Có "hàng đang trên đường" — 2 bước: xuất kho nguồn rồi xác nhận nhận tại đích |
| Số lượng lô/lần | 1 lô phụ | Nhiều lô phụ, nhiều vật tư trong 1 phiếu |
| Vị trí đích | Người dùng tự chọn ngay lúc kéo-thả | Kho nguồn **không** cần biết vị trí đích cụ thể; kho đích tự chọn vị trí lưu trữ khi `ConfirmArrival` |

⚠️ **API Transfer mới PHẢI từ chối tạo phiếu nếu `fromWarehouseId === toWarehouseId`** (trả lỗi `SameWarehouseTransfer`, gợi ý FE dùng chức năng Sơ đồ kho thay thế) — tránh 2 tính năng chồng chéo nhau.

## 3. Domain model đề xuất

Theo đúng pattern đã dùng cho Receipt/Issue (`Receipt` → `ReceiptEntry` → `ReceiptLot`/`ReceiptSubLot`):

```
TransferOrder (header)
 ├─ TransferId            (PK, ví dụ "TRF-000123")
 ├─ TransferDate
 ├─ FromWarehouseId        (FK Warehouse)
 ├─ ToWarehouseId          (FK Warehouse)
 ├─ RequestedByEmployeeId  (FK Employee — người tạo phiếu, thuộc kho nguồn)
 ├─ ReceivedByEmployeeId   (FK Employee, nullable — người xác nhận nhận hàng, thuộc kho đích)
 ├─ Status                 (enum TransferStatus)
 ├─ Note
 ├─ DepartedAt             (nullable DateTime — thời điểm ConfirmDeparture)
 └─ CompletedAt            (nullable DateTime — thời điểm ConfirmArrival)

TransferEntry (1 dòng = 1 vật tư trong phiếu)
 ├─ TransferEntryId
 ├─ TransferId             (FK)
 ├─ MaterialId
 └─ TotalQuantity          (tổng số lượng của vật tư này trong phiếu, = tổng các TransferSubLot bên dưới)

TransferSubLot (1 dòng = 1 lô phụ cụ thể bị di chuyển — đơn vị vận hành thực tế)
 ├─ TransferSubLotId
 ├─ TransferEntryId        (FK)
 ├─ MaterialSubLotId        (FK MaterialSubLot — lô phụ đang được chuyển)
 ├─ LotNumber
 ├─ Quantity                (số lượng chuyển — mặc định = toàn bộ quantity hiện có của sub-lot, xem mục 7)
 ├─ FromLocationId          (vị trí tại kho nguồn — snapshot tại thời điểm tạo phiếu)
 └─ ToLocationId             (nullable cho tới khi ConfirmArrival — vị trí tại kho đích do người nhận chọn)
```

```csharp
public enum TransferStatus
{
    Pending,     // Vừa tạo — chưa trừ tồn kho nguồn, có thể Cancel tự do
    InTransit,   // Đã ConfirmDeparture — đã trừ tồn kho nguồn, hàng "đang trên đường"
    Done,        // Đã ConfirmArrival — đã cộng tồn kho đích
    Cancelled    // Huỷ — nếu huỷ sau khi đã InTransit thì phải hoàn tồn kho nguồn
}
```

> Đặt tên `TransferStatus` (không tái dùng `ReceiptStatus`/`IssueStatus`) vì state machine khác nhau — Transfer không có `Suspended`/`InProgress`, thay vào đó có `InTransit` là trạng thái đặc thù.

## 4. Vòng đời trạng thái (State Machine)

```
Pending ──ConfirmDeparture──▶ InTransit ──ConfirmArrival──▶ Done
   │                              │
   └──────────CancelTransfer──────┘
                (Cancel từ Pending: no-op tồn kho;
                 Cancel từ InTransit: phải hoàn tồn kho nguồn)
```

- Không cho phép `Cancel` khi đã ở `Done`.
- Không cho phép `ConfirmArrival` khi chưa `ConfirmDeparture` (phải đi từ `InTransit`).
- Không cho phép sửa `entries` sau khi đã rời `Pending`.

## 5. Endpoint

Base path: `/WarehouseAPI/Transfer` (controller mới `TransferController`).

| # | Method | Endpoint | Mô tả |
|---|---|---|---|
| 1 | POST | `/Transfer/CreateTransfer` | Tạo phiếu điều chuyển (status = `Pending`) |
| 2 | GET | `/Transfer/GetAllTransfers` | Danh sách phiếu, filter theo status/kho/ngày |
| 3 | GET | `/Transfer/GetTransferById/{id}` | Chi tiết 1 phiếu (kèm entries + sub-lots) |
| 4 | PUT | `/Transfer/ConfirmDeparture/{id}` | Xác nhận đã xuất kho nguồn → `InTransit`, trừ tồn |
| 5 | PUT | `/Transfer/ConfirmArrival` | Xác nhận đã nhận tại kho đích → `Done`, cộng tồn, gán `ToLocationId` |
| 6 | PUT | `/Transfer/CancelTransfer/{id}` | Huỷ phiếu (hoàn tồn nếu đang `InTransit`) |

### 5.1. `POST /Transfer/CreateTransfer`

Request:

```ts
CreateTransferCommand {
  fromWarehouseId: string
  toWarehouseId: string
  requestedByEmployeeId: string
  transferDate: string        // ISO 8601
  note?: string
  entries: {
    materialId: string
    materialSubLotId: string   // lô phụ cụ thể cần chuyển, chọn tại kho nguồn
    lotNumber: string
    quantity: number           // mặc định = toàn bộ số lượng hiện có của sub-lot (xem mục 7)
  }[]
}
```

Ví dụ:

```json
{
  "fromWarehouseId": "WH-HCM",
  "toWarehouseId": "WH-HN",
  "requestedByEmployeeId": "NV-102",
  "transferDate": "2026-09-14T00:00:00Z",
  "note": "Điều chuyển hỗ trợ đơn hàng gấp cho kho HN",
  "entries": [
    { "materialId": "VT-001", "materialSubLotId": "SL81", "lotNumber": "LOT-2026-08-01", "quantity": 100 }
  ]
}
```

Response: `TransferOrderDTO` (xem mục 5.3) với `status = "Pending"`.

Backend cần validate:
- `fromWarehouseId !== toWarehouseId` (mục 2).
- Mỗi `materialSubLotId` phải đang **thực sự nằm trong `fromWarehouseId`** và có `quantity` khả dụng ≥ số lượng yêu cầu.
- Sub-lot **không đang có StockTake Pending** — giữ nguyên ràng buộc như `MoveMaterialSubLot` (mục 4 trong tài liệu đó).
- `entries` không được rỗng.

> Ở bước `CreateTransfer`, **chưa trừ tồn kho** — chỉ giữ chỗ ("soft lock") để tránh 2 phiếu cùng chọn 1 sub-lot đang chờ duyệt; xem mục 7 về cách xử lý lock.

### 5.2. `GET /Transfer/GetAllTransfers`

Query params (tất cả optional):

| Param | Kiểu | Ghi chú |
|---|---|---|
| `status` | `TransferStatus` | Lọc theo trạng thái |
| `fromWarehouseId` | string | |
| `toWarehouseId` | string | |
| `fromDate`, `toDate` | ISO 8601 | Theo `TransferDate` |
| `pageNumber`, `itemsPerPage` | int | Theo đúng convention `QueryResult<T>` ở mục 3 của `API_Guide_For_Frontend.md` — **khuyến nghị áp dụng phân trang ngay từ đầu** cho endpoint này (khác với phần lớn API "GetAll" cũ không phân trang), vì số phiếu điều chuyển sẽ tăng liên tục theo thời gian |

Response:

```json
{
  "results": [ /* TransferOrderSummaryDTO[] — không kèm entries, chỉ header */ ],
  "totalItems": 42
}
```

### 5.3. `GET /Transfer/GetTransferById/{id}`

Response `TransferOrderDTO`:

```json
{
  "transferId": "TRF-000123",
  "transferDate": "2026-09-14T00:00:00Z",
  "fromWarehouseId": "WH-HCM",
  "toWarehouseId": "WH-HN",
  "requestedByEmployeeId": "NV-102",
  "receivedByEmployeeId": null,
  "status": "InTransit",
  "note": "Điều chuyển hỗ trợ đơn hàng gấp cho kho HN",
  "departedAt": "2026-09-14T08:00:00Z",
  "completedAt": null,
  "entries": [
    {
      "transferEntryId": "TRE-1",
      "materialId": "VT-001",
      "materialName": "Cao su tổng hợp SBR",
      "totalQuantity": 100,
      "subLots": [
        {
          "transferSubLotId": "TSL-1",
          "materialSubLotId": "SL81",
          "lotNumber": "LOT-2026-08-01",
          "quantity": 100,
          "fromLocationId": "HCM01.1.2.2.1",
          "toLocationId": null
        }
      ]
    }
  ]
}
```

### 5.4. `PUT /Transfer/ConfirmDeparture/{id}`

Không cần body (hoặc body rỗng `{}`). Backend thực hiện:
1. Kiểm tra `status === "Pending"`, nếu không → lỗi `InvalidTransferStatus`.
2. Với mỗi `TransferSubLot`: trừ `Quantity` khỏi `MaterialSubLot` tại `FromLocationId` (nếu trừ hết → xoá/đóng sub-lot đó, giống cách Issue trừ tồn khi xuất kho — tái dùng logic hiện có nếu có).
3. Ghi `StockLocationHistory` dòng `Outbound` tại `FromLocationId` (tái dùng đúng cơ chế của `MoveMaterialSubLot`, mục 6 trong tài liệu đó) với `TransactionType = Transfer`.
4. Set `Status = InTransit`, `DepartedAt = now`.

Response: `TransferOrderDTO` đã cập nhật.

### 5.5. `PUT /Transfer/ConfirmArrival`

Cần body vì người nhận phải **chọn vị trí lưu trữ tại kho đích cho từng sub-lot** (khác `ConfirmDeparture` chỉ cần id trên route):

```ts
ConfirmArrivalCommand {
  transferId: string
  receivedByEmployeeId: string
  subLotPlacements: {
    transferSubLotId: string
    toLocationId: string       // vị trí tại kho đích, phải thuộc toWarehouseId
  }[]
}
```

Backend thực hiện:
1. Kiểm tra `status === "InTransit"`, nếu không → `InvalidTransferStatus`.
2. Kiểm tra mọi `transferSubLotId` thuộc đúng `transferId` và có đủ `subLotPlacements` cho **toàn bộ** sub-lot của phiếu (không cho nhận thiếu — nếu cần hỗ trợ "nhận từng phần", xem mục 9 phần mở rộng).
3. Với mỗi placement: kiểm tra sức chứa `toLocationId` — **tái dùng chính xác logic `LocationCapacityExceeded`** đã có ở `MoveMaterialSubLot` (mục 5 tài liệu đó), trả cùng cấu trúc `detail` để FE tái dùng UI hiển thị lỗi.
4. Tạo/cộng `MaterialSubLot` mới tại `toLocationId` của `toWarehouseId`.
5. Ghi `StockLocationHistory` dòng `Inbound` tại `toLocationId`.
6. Set `Status = Done`, `CompletedAt = now`, `ReceivedByEmployeeId`.

### 5.6. `PUT /Transfer/CancelTransfer/{id}`

Body: `{ "reason"?: string }`.

- Nếu `status === "Pending"`: chỉ đổi `Status = Cancelled`, không đụng tồn kho (chưa trừ gì).
- Nếu `status === "InTransit"`: hoàn trả `Quantity` về lại `FromLocationId` cho từng `TransferSubLot`, ghi thêm `StockLocationHistory` dòng hoàn tồn, rồi mới đổi `Status = Cancelled`.
- Nếu `status` đã là `Done`/`Cancelled`: lỗi `InvalidTransferStatus`.

## 6. Các trường hợp lỗi

Theo đúng envelope chuẩn `{ code, message, detail }`, HTTP 400:

| # | Tình huống | `code` | `detail` |
|---|---|---|---|
| 1 | `transferId` không tồn tại | `NotFound.Transfer` | `{ entityType: "Transfer", entityId }` |
| 2 | `materialSubLotId` không tồn tại | `NotFound.MaterialSubLot` | `{ entityType: "MaterialSubLot", entityId }` |
| 3 | `fromWarehouseId === toWarehouseId` | `SameWarehouseTransfer` | `{ warehouseId }` — gợi ý FE: "Dùng Sơ đồ kho để di dời trong cùng 1 kho" |
| 4 | Sub-lot không đủ số lượng khả dụng | `InsufficientQuantity` | `{ materialSubLotId, requested, available }` |
| 5 | Gọi sai thứ tự trạng thái (vd. `ConfirmArrival` khi đang `Pending`) | `InvalidTransferStatus` | `{ transferId, currentStatus, expectedStatus }` |
| 6 | Sub-lot đang có StockTake Pending | `Unexpected` (giữ nhất quán với `MoveMaterialSubLot`) | message gốc |
| 7 | Vị trí đích vượt sức chứa (`ConfirmArrival`) | `LocationCapacityExceeded` | giống hệt cấu trúc ở `MoveMaterialSubLot_API.md` mục 5 |
| 8 | `ConfirmArrival` thiếu placement cho 1 sub-lot nào đó | `IncompleteArrivalPlacement` | `{ missingTransferSubLotIds: string[] }` |

## 7. Xử lý khoá tồn kho khi đang ở trạng thái `Pending` (tránh double-booking)

Vì `CreateTransfer` **chưa trừ tồn** (chỉ trừ khi `ConfirmDeparture`), cần tránh việc 2 phiếu Transfer (hoặc 1 Transfer + 1 Issue/MoveMaterialSubLot) cùng chọn trùng 1 sub-lot rồi cả hai đều "hợp lệ" tại thời điểm tạo. Đề xuất 2 cách, chọn theo mức độ nghiêm ngặt cần thiết:

- **Đơn giản (khuyến nghị cho bản đầu)**: không khoá trước — chỉ **validate lại số lượng khả dụng ngay tại thời điểm `ConfirmDeparture`** (nguồn sự thật cuối cùng, giống cách `MoveMaterialSubLot` đã làm với `LocationCapacityExceeded`). Rủi ro: phiếu có thể bị từ chối ở bước Confirm nếu tồn đã bị dùng bởi giao dịch khác — chấp nhận được vì tần suất thấp.
- **Chặt chẽ hơn**: đánh dấu `ReservedQuantity` trên `MaterialSubLot` khi `CreateTransfer`, trừ vào "khả dụng" của các nghiệp vụ khác (Issue, MoveMaterialSubLot, Transfer khác) cho tới khi `ConfirmDeparture` hoặc `CancelTransfer`. Phức tạp hơn, chỉ làm nếu tần suất tạo phiếu cao và xung đột thực tế xảy ra.

## 8. Tích hợp với Overview / Realtime (nếu đã triển khai SignalR)

Nếu Backend đã làm theo [`Realtime_Overview_SignalR_Guide.md`](./Realtime_Overview_SignalR_Guide.md), cần thêm 1 reason mới vào `OverviewChangeReason`:

```csharp
public enum OverviewChangeReason
{
    ReceiptChanged,
    IssueChanged,
    StockTakeChanged,
    StockAdjustmentChanged,
    TransferChanged,   // MỚI
    Other
}
```

Gọi `_overviewNotifier.NotifyOverviewChangedAsync(OverviewChangeReason.TransferChanged, ct)` sau khi `ConfirmDeparture`/`ConfirmArrival`/`CancelTransfer` thành công (những thao tác này đổi số lượng tồn theo kho — đúng dữ liệu mà `GetWarehouseInventoryMovementStats` đang thống kê).

## 9. Phân quyền (role) đề xuất

Theo 3 role hiện có (`Admin`/`Manager`/`Staff`, xem `Role_Authorization_Requirements.md`):

| Endpoint | Role tối thiểu | Lý do |
|---|---|---|
| `CreateTransfer`, `GetAllTransfers`, `GetTransferById`, `CancelTransfer` | `Manager`, `Admin` | Tạo/huỷ phiếu là quyết định điều phối hàng hoá giữa kho, tương đương mức quyền "Quản lý nhập kho/xuất kho" hiện tại |
| `ConfirmDeparture` | `Manager`, `Admin` **thuộc kho nguồn** | Xác nhận đã xuất kho — nếu hệ thống chưa có khái niệm "nhân viên gắn với 1 kho cụ thể", tạm thời chỉ cần role, ghi chú lại đây để bổ sung sau |
| `ConfirmArrival` | `Manager`, `Admin` **thuộc kho đích** | Bắt buộc là người khác kho nguồn xác nhận — tránh 1 người tự tạo + tự xác nhận cả 2 đầu, giảm rủi ro gian lận số liệu |

⚠️ Hệ thống hiện tại **chưa có khái niệm phân quyền theo từng kho cụ thể** (role chỉ có 3 cấp toàn hệ thống) — việc "chỉ người thuộc kho đích mới được `ConfirmArrival`" cần được Backend cân nhắc bổ sung field liên kết `Employee ↔ Warehouse` nếu muốn enforce ở tầng API; nếu chưa có, tạm thời chỉ enforce ở role chung và ghi nhận `receivedByEmployeeId` để truy vết sau.

## 10. Việc phía Frontend (tham khảo — không thuộc phạm vi Backend)

1. Thêm mục menu "Điều chuyển kho" trong `menuConfig.js`, route `/transfer`, `roles: ['Manager', 'Admin']`.
2. Màn hình `CreateTransfer` — chọn kho nguồn/đích, chọn vật tư + lô phụ (dùng lại `materialSubLotApi.getMaterialSubLotsByLocationId` hoặc API tương đương theo kho), thêm dòng, gọi `POST /Transfer/CreateTransfer`.
3. Màn hình `ManageTransfer` — danh sách phiếu, filter theo status/kho, nút `ConfirmDeparture` cho phiếu `Pending` (hiện ở phía kho nguồn), nút `ConfirmArrival` cho phiếu `InTransit` (hiện ở phía kho đích, cho chọn vị trí lưu trữ đích).
4. Thêm tab `TransferHistory` trong `History.jsx`.
5. Xử lý lỗi `LocationCapacityExceeded` tái dùng đúng UI đã làm cho Sơ đồ kho (`storage.capacityExceeded` trong i18n).

## 11. Checklist cho Backend Developer

- [ ] Entity `TransferOrder`, `TransferEntry`, `TransferSubLot` + enum `TransferStatus`
- [ ] `TransferController` với 6 endpoint ở mục 5
- [ ] Validate `fromWarehouseId !== toWarehouseId` ngay ở `CreateTransfer` (lỗi `SameWarehouseTransfer`)
- [ ] `ConfirmDeparture`: trừ tồn kho nguồn + ghi `StockLocationHistory (Outbound)`
- [ ] `ConfirmArrival`: nhận `subLotPlacements`, validate sức chứa (tái dùng logic `LocationCapacityExceeded`), cộng tồn kho đích + ghi `StockLocationHistory (Inbound)`
- [ ] `CancelTransfer`: hoàn tồn đúng cách nếu đang `InTransit`
- [ ] Toàn bộ lỗi theo đúng envelope `{ code, message, detail }`, HTTP 400 (mục 6)
- [ ] Phân trang cho `GetAllTransfers` ngay từ đầu (khác các API "GetAll" cũ)
- [ ] (Nếu có SignalR) thêm `OverviewChangeReason.TransferChanged` + gọi notifier sau 3 thao tác đổi tồn
- [ ] Áp role `Manager`/`Admin` theo mục 9
- [ ] Xác nhận lại với Frontend: tên field DTO, route path, cấu trúc `subLotPlacements` — trước khi FE tích hợp
