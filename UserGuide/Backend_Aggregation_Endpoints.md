# Backend Aggregation Endpoints: Spec for WMS.Backend.Practice

New read-only endpoints that `WMS.Backend.Practice` must provide so `WMS.MCPServer` can answer aggregated questions through the backend API only (no SQL access). The logic is ported from the SQL that `WMS.AIService` runs today, in `app/rag/tools.py` and `app/rag/warehouse_tools.py`. Those functions are the reference implementation: when this document and the SQL differ, check with the owner. Tests for the SQL are in `tests/test_warehouse_sql.py`, and the questions to answer are in `docs/AI_Chatbot_Question_Catalog.md`.

Companion document: `docs/MCP_Server_Plan.md`.

## 1. Conventions

**Where.** One new controller, for example `InventoryReportController`, route `WarehouseAPI/[controller]/<Action>` like the other controllers. All endpoints are `GET`, `[Authorize(Roles = "Manager,Admin")]`, and never change data. Add the matching MediatR queries in `WMS.Practice.Application` and keep the existing layering.

**Naming.** JSON is camelCase like the existing responses (`warehouseId`, `existingQuantity`). Query parameters are camelCase too.

**Dates.** Order and log dates are `timestamp without time zone` in Vietnam local time (UTC+7). Accept `YYYY-MM-DD`. `from` is inclusive from 00:00:00 and `to` is inclusive for the whole day, implemented as `date < to + 1 day`. Do not convert time zones.

**Matching.** Text filters that say "partial" are case-insensitive `ILIKE '%value%'` with `\`, `%` and `_` escaped (see `like()` in `app/rag/tool_base.py`). Filters that say "exact" are case-insensitive equality and the response returns the stored spelling. Use bound parameters only. Identifiers and grouping columns come from fixed lists, never from request text.

**Unknown vs empty.** If an exact id filter (warehouse, material, lot, location) does not exist, return `404` with a message such as `Warehouse X not found`, so that "no data" is different from "wrong id". A valid id with no rows returns `200` with an empty list.

**Units.** A material's unit is `MaterialProperties.PropertyValue` where `PropertyName = 'Unit'` (take `max` of the trimmed value, treat the text `None` as null). Quantities of different materials are never added together: every quantity row includes `materialId`, `materialName` and `unit`, and aggregations always group by material.

**Paging.** No offsets. Every list takes `limit` (default and maximum per endpoint below) and returns:

```json
{ "totalMatched": 37, "truncated": false, "rows": [ ... ] }
```

Fetch `limit + 1` rows to compute `truncated`; use `count(*) OVER ()` for `totalMatched` where the endpoint says so.

**Performance.** Run in one read-only transaction with a statement timeout of 5 s. Return `408`/`503` with a clear message on timeout rather than a partial result. The queries are made for a database of this size; add an index only if measurement shows a need.

**Errors.** `400` for invalid parameters (the message names the parameter), `401`/`403` from the existing auth, `404` for unknown ids, as above.

**Warehouse restriction.** Nothing links users to warehouses today. Route every query through one function (like `allowed_warehouses(user)` in `app/core/security.py`) that returns "all". If a restriction is added later, it applies in one place.

## 2. Data facts the logic depends on

1. **Issue quantities in `InventoryLogs`** are stored negative, but older data may be positive. A signed change is:
   `Issue` -> `-abs(ChangedQuantity)`, `Receipt` -> `abs(ChangedQuantity)`, any other type (adjustment) -> `ChangedQuantity` as stored.
2. **Orders without entry lines exist.** Order counts must use `LEFT JOIN` on entries and be computed separately from per-material quantity rows. Summing per-material `orderCount` would count one order several times.
3. **Lot numbers.** For receipts it is `InventoryReceiptEntries.LotNumber`; for issues it is `IssueLots.MaterialLotId` (through `InventoryIssueEntryId`).
4. **Quantity columns.** Receipt entries: `ImportedQuantity`. Issue entries: `RequestedQuantity`. The response says which one it means (`totalQuantityMeans`).
5. **Volume and fill rate.**
   - Material size properties (`MaterialProperties`, numeric text): `PacketSize`, `VolumePacket`. Location size properties (`LocationProperties`): `Length`, `Width`, `Height`.
   - Parse a property only if it matches `^[0-9]+([.][0-9]+)?([eE][-+]?[0-9]+)?$` after trimming; otherwise it is null (never fail the query on bad text).
   - `maxVolume = Length * Width * Height` (null if any is missing).
   - Used volume of a sub-lot = `ExistingQuantity / PacketSize * VolumePacket` (null when `PacketSize` is 0 or null, or `VolumePacket` is null). A location's used volume is the sum over its sub-lots with `ExistingQuantity > 0`.
   - `fillRate = usedVolume / maxVolume * 100`.
   - **Location status:** `empty` when it has no lots; `full` when `fillRate >= 95` (same rule as the backend's location status; keep one shared constant); otherwise `occupied`.
   - Count `sublotsWithoutVolume`: sub-lots whose material has no volume or packet size, so the client can warn that the fill rate is a lower bound.
6. **Stock** means `MaterialSubLots.ExistingQuantity > 0`, joined to `MaterialLots` (for the material) and `Locations` (for the warehouse).
7. **Location prefix.** `BTP01.1.1` matches the location itself and everything below it (`BTP01.1.1.*`), not `BTP01.1.10`. Implement as `LocationId ILIKE exact OR LocationId ILIKE 'prefix.%'`.
8. **Lot status values:** `Pending`, `InProgress`, `Done`, `Cancelled`, `HoldOn`, `IsBlocked`. **Order status values:** `Pending`, `Suspended`, `InProgress`, `Done`, `Cancelled`. **Stock take status:** `Pending`, `Suspended`, `InProgress`, `Done`, `Cancelled`, `Blocked`.

## 3. Endpoints

### 3.1 `GET InventoryReport/SearchOrders`

List receipt or issue orders. Reference: `search_orders` and `build_filters` in `app/rag/tools.py`.

| Parameter | Type | Notes |
|---|---|---|
| `kind` | `receipt` \| `issue` | required |
| `orderId` | string | partial |
| `purchaseOrder` | string | partial, on entries |
| `lotNumber` | string | partial; receipts: entry lot; issues: `IssueLots.MaterialLotId` |
| `partner` | string | partial on supplier (receipt) or customer (issue) name or id |
| `material` | string | partial on entry `MaterialId`, entry `MaterialName` or `Materials.MaterialName` |
| `warehouse` | string | partial on warehouse name or id |
| `status` | repeatable | one or more order statuses |
| `from`, `to` | date | on `ReceiptDate` / `IssueDate` |
| `limit` | int | default 20, max 50 |

Entry-level filters (`purchaseOrder`, `material`, `lotNumber`) apply with `EXISTS` on the entries, so an order is listed once. Order by date descending, then id.

Row: `orderId`, `orderDate`, `status`, `partner`, `warehouse`, `employee`.

### 3.2 `GET InventoryReport/OrderDetail`

Exists in part as `GetReceiptById` / `GetIssueById`. Add this endpoint only if those do not return units and lot numbers. Parameters: `kind`, `orderId` (exact). Returns the header (as in 3.1) and up to 200 lines: `materialId`, `materialName` (`Materials` first, entry name as fallback), `unit`, `quantity`, `purchaseOrder`, `note`, `lotNumber`, and for issues also `lotStatus`. `404` when the order does not exist.

### 3.3 `GET InventoryReport/OrderStatistics`

Totals of orders by one dimension. Reference: `order_statistics` in `app/rag/tools.py`.

Parameters: all filters of 3.1 except `limit`, plus `groupBy` (required): `material` | `partner` | `warehouse` | `month` | `status`.

Group expressions (fixed list): `partner` -> partner name; `warehouse` -> warehouse name; `month` -> `to_char(date, 'YYYY-MM')`; `status` -> order status; `material` -> no extra key.

Logic:
1. Rows: group by the chosen key **and always by material and unit** (quantities of different units cannot be added): `orderCount = count(DISTINCT orderId)`, `totalQuantity = sum(entry quantity)`. Entries are joined with `JOIN`, so orders without lines do not appear here. Order by `totalQuantity` descending. Limit 200.
2. `orderTotals` is a **second query**: `count(DISTINCT orderId)` per group key (or one total when `groupBy = material`), using `LEFT JOIN` on entries, so orders without lines are counted.
3. Apply the same order and entry filters to both queries.

Response:

```json
{
  "totalQuantityMeans": "received quantity",
  "orderTotals": [ { "month": "2026-11", "orderCount": 12 } ],
  "truncated": false,
  "rows": [
    { "month": "2026-11", "materialId": "M01", "materialName": "Steel", "unit": "kg",
      "orderCount": 5, "totalQuantity": 1200 }
  ]
}
```

`totalQuantityMeans` is `received quantity` for receipts and `requested issue quantity` for issues. The grouping key field is named after `groupBy` and is absent when `groupBy = material`.

### 3.4 `GET InventoryReport/WarehouseSummary`

Occupancy and content per warehouse. Reference: `get_warehouse_summary` and `_location_cte` in `app/rag/warehouse_tools.py`.

Parameters: `warehouseId` (exact, optional; all warehouses when omitted).

Per warehouse (all warehouses are returned, including those with no locations, with zeros):

| Field | Meaning |
|---|---|
| `warehouseId`, `warehouseName` | |
| `locationCount` | all locations |
| `emptyLocations`, `occupiedLocations`, `fullLocations` | by the status rule in section 2.5 |
| `locationsWithoutDimensions` | locations where `maxVolume` is null |
| `fillRatePercent` | `sum(usedVolume) over locations with dimensions / sum(maxVolume) * 100`, rounded to 2 decimals; null if no volume |
| `lotCount`, `materialCount` | distinct lots and distinct materials **counted from sub-lots with stock** (a lot can sit in several locations) |

Limit 50 warehouses.

### 3.5 `GET InventoryReport/SearchLocations`

Locations with fill rate and status. Reference: `search_locations`.

| Parameter | Type | Notes |
|---|---|---|
| `warehouseId` | string | exact; `404` if unknown |
| `locationPrefix` | string | zone, aisle or column; `404` if nothing matches (section 2.7) |
| `status` | `empty` \| `occupied` \| `full` | |
| `minRate`, `maxRate` | number >= 0 | fill rate percent |
| `minLots` | int >= 1 | minimum number of different lots |
| `problem` | `missing_dimensions` \| `over_capacity` | `maxVolume` is null; `fillRate > 100` |
| `limit` | int | default 20, max 50 |

Row: `locationId`, `warehouseId`, `status`, `fillRatePercent` (1 decimal), `lotCount`, `maxVolume`, `sublotsWithoutVolume`. Order by `locationId`. Response includes `totalMatched`.

### 3.6 `GET InventoryReport/StockSummary`

Stock grouped by material, warehouse, location or lot. Reference: `get_stock_summary`.

| Parameter | Type | Notes |
|---|---|---|
| `groupBy` | `material` \| `warehouse` \| `location` \| `lot` | default `material` |
| `warehouseId` | string | exact |
| `materialId` | string | exact |
| `materialClass` | string | partial on class id or name |
| `locationPrefix` | string | section 2.7 |
| `stockLevel` | `out_of_stock` \| `below_minimum` | only with `groupBy = material` (`400` otherwise) |

Logic: stock rows come from section 2.6 with the warehouse/location filters. Group by the chosen key **and always by material and unit**. Fields: `totalQuantity` (`sum(ExistingQuantity)`, 0 if none), `lotCount`, `locationCount`. Sort by the key, then `totalQuantity` descending, then material id. Limit 200, with `totalMatched`.

`stockLevel` keeps materials that have no stock (use a left join from `Materials`):
- `out_of_stock`: `totalQuantity = 0`.
- `below_minimum`: `totalQuantity < minimumStock`, where `MinimumStockLevel` is a numeric `MaterialProperties` value (section 2.5 parsing). Include `minimumStock` in the row. Materials without that property are not returned.

### 3.7 `GET InventoryReport/FindLots`

Lots filtered by state, age and stock. Reference: `find_lots`.

| Parameter | Type | Notes |
|---|---|---|
| `materialId` | string | exact |
| `warehouseId` | string | exact; restricts to lots that have stock there |
| `status` | repeatable | lot status; matches `MaterialLots.LotStatus` **or** any of its sub-lots' `SubLotStatus` |
| `maxQuantity` | number >= 0 | lots at or below this stock |
| `receivedBefore` | date | first receipt date earlier than this |
| `neverIssued` | bool | no `IssueLots` row for the lot with `LotStatus <> 'Cancelled'` |
| `sort` | `oldest` \| `newest` \| `quantity_asc` \| `quantity_desc` | default `oldest` |
| `limit` | int | default 20, max 50 |

Logic:
- Lot stock = `sum(ExistingQuantity)` of its sub-lots (with a warehouse filter, only sub-lots in that warehouse, and then only lots with such stock are returned).
- Received date = `min(ReceiptDate)` of the receipts whose entries carry this lot number.
- Without a `status` filter, return only lots with stock `> 0`. With `status`, return matching lots even with 0 stock (a blocked or on-hold lot is interesting even when empty).

Row: `lotNumber`, `materialId`, `materialName`, `unit`, `status`, `quantity`, `warehouses` (comma separated), `receivedDate`. Includes `totalMatched`.

### 3.8 `GET InventoryReport/MovementReport`

Opening, received, issued, adjusted and closing quantities for a period, reconciled against current stock. Reference: `inventory_movement_report`.

| Parameter | Type | Notes |
|---|---|---|
| `from`, `to` | date | required, `from <= to` (`400` otherwise) |
| `warehouseId` | string | exact |
| `materialId` | string | exact |
| `groupBy` | `material` \| `warehouse` \| `lot` | default `material`. Key columns: `material` -> materialId; `warehouse` -> warehouseId + materialId; `lot` -> lotNumber + materialId |

Logic, using the signed change from section 2.1 on `InventoryLogs` (material from `MaterialLots` through `LotNumber`, warehouse from the log):
- `opening = sum(change)` where `TransactionDate < from`.
- `received = sum(change)` where type `Receipt` and the date is in the period.
- `issued = -sum(change)` where type `Issue` and the date is in the period (a positive number).
- `adjusted = sum(change)` where the type is neither `Receipt` nor `Issue` and the date is in the period.
- `closing = opening + received - issued + adjusted`.
- `fromLogs = sum(change)` over **all** logs with no date limit (not only up to `to`).
- `currentStock = sum(ExistingQuantity)` of sub-lots where `ExistingQuantity <> 0`, with the same warehouse and material filters, grouped by the same keys.
- Combine the log side and the stock side with a **full outer join** on the key columns, so stock without logs and logs without stock both appear.
- `reconciled = abs(fromLogs - currentStock) < 0.000001` per row, and top-level `reconciled` is true only if all rows are.
- Drop rows where all of `opening`, `received`, `issued`, `adjusted` and `currentStock` are 0.
- Order by `issued` descending, `received` descending, then the key. Limit 200, with `totalMatched`.

Response top level: `from`, `to`, `reconciled`, `truncated`, `totalMatched`, `rows`. Row: key columns, `materialName`, `unit`, `opening`, `received`, `issued`, `adjusted`, `closing`, `currentStock`, `reconciled`.

Note: `closing` is computed up to `to`, `currentStock` is as of now. They match only when `to` is today and nothing is unrecorded; the `reconciled` flag compares the full log with the current stock, as stated above, so it says whether the log is complete, not whether the period is current.

### 3.9 `GET InventoryReport/SearchStockTakes`

Stock takes with totals. Reference: `search_stock_takes`. The existing `StockTake/GetAllStockTakes` has no filters or totals.

| Parameter | Type | Notes |
|---|---|---|
| `warehouseId` | string | exact |
| `lotNumber` | string | exact |
| `status` | repeatable | stock take status; "waiting for approval" = `Pending` |
| `type` | `Periodic` \| `Continuous` \| `Cycle` \| `Random` | |
| `reason` | `Damaged` \| `Expired` \| `Missing` \| `Overstock` \| `Understock` \| `Recount` \| `QualityReassessment` | |
| `from`, `to` | date | on `AdjustmentDate` |
| `limit` | int | default 20, max 50 |

Row: `stockTakeId`, `date`, `warehouseId`, `lotNumber`, `materialName`, `unit`, `before` (`PreviousQuantity`), `after` (`AdjustedQuantity`), `difference` (`after - before`), `reason`, `status`, `type`, `note`, `employee`, `differenceByLocation` (from `StockTakeSubLots`: `LocationId: QuantityDifference` joined with `; `). Order by date descending, then id. Includes `totalMatched`.

`totals` (same filters, up to 200 rows): grouped by `status`, `reason`, `materialName`, `unit`: `stockTakeCount`, `totalDifference` (sum of `after - before`).

### 3.10 `GET InventoryReport/LocationHistory` (optional)

`Location/GetStockLocationHistoriesByLocationId` exists. Add this only to get the totals. Parameters: `locationId` (exact, `404` if unknown), `from`, `to`, `limit` (default 20, max 50). Returns events (`time`, `movement` = `MovementType`, `quantity`, `unit`, `lotNumber`, `materialName`, newest first) and `totals` grouped by `movement`, `materialName`, `unit`: `eventCount`, `totalQuantity` (up to 50 rows). Source: `StockLocationHistories` (`EventDate`).

## 4. Order of work

Suggested order, by value for the Question Catalog:

1. 3.6 `StockSummary` and 3.7 `FindLots` (stock questions, most frequent).
2. 3.4 `WarehouseSummary` and 3.5 `SearchLocations` (share the location fill-rate query).
3. 3.3 `OrderStatistics` and 3.1 `SearchOrders` (share the filter builder).
4. 3.8 `MovementReport`.
5. 3.9 `SearchStockTakes`, then the optional 3.2 and 3.10.

## 5. Tests

Mirror the cases of `tests/test_warehouse_sql.py` and seed a small dataset that contains:

- An order with no entry lines (counted in `orderTotals`, absent from `rows`).
- Two materials with different units in the same group (never summed).
- An issue log stored with a positive quantity and one with a negative quantity (same effect on stock).
- A location at 94.9%, 95.0% and over 100% fill (status `occupied`, `full`, `over_capacity`), and one without dimensions.
- A material with no `PacketSize` (counted in `sublotsWithoutVolume`).
- `BTP01.1.1` and `BTP01.1.10` (prefix must not match the second).
- A lot with 0 stock and status `IsBlocked` (returned with `status` filter, hidden without).
- A movement report where the log and the current stock differ (`reconciled = false`) and one where stock exists with no logs.
- Unknown warehouse, material, lot and location ids (`404`), invalid date range (`400`), invalid `stockLevel` with a non-material `groupBy` (`400`).
- A Staff token (`403`) and a Manager token (`200`) on each endpoint.
- A statement timeout is reported as an error, not as empty data.

## 6. After the backend ships

`WMS.MCPServer` adds one tool per endpoint, with the same name as the AIService tool where one exists (`order_statistics`, `get_warehouse_summary`, `search_locations`, `get_stock_summary`, `find_lots`, `get_inventory_movement_report`, `search_stock_takes`, `search_orders`). Update `docs/AI_Chatbot_Question_Catalog.md` if a question needs a new parameter. `WMS.AIService` can keep its SQL tools; moving it to these endpoints is a separate decision.
