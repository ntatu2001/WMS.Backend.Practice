namespace WMS.Practice.Application.Services.InventoryReports
{
    public partial class InventoryReportService
    {
        // Fixed names of the receipt and issue tables, so one builder serves both kinds.
        private sealed record OrderKind(
            string Table, string Id, string Date, string Status, string PartnerTable, string PartnerKey, string PartnerName,
            string PartnerFk, string EntryTable, string EntryFk, string EntryQuantity, string QuantityMeans);

        private static readonly OrderKind Receipt = new(
            "InventoryReceipts", "InventoryReceiptId", "ReceiptDate", "ReceiptStatus", "Suppliers", "SupplierId", "SupplierName",
            "SupplierId", "InventoryReceiptEntries", "InventoryReceiptId", "ImportedQuantity", "received quantity");

        private static readonly OrderKind Issue = new(
            "InventoryIssues", "InventoryIssueId", "IssueDate", "IssueStatus", "Customers", "CustomerId", "CustomerName",
            "CustomerId", "InventoryIssueEntries", "InventoryIssueId", "RequestedQuantity", "requested issue quantity");

        private static OrderKind KindOf(string? kind) => OneOf(kind, "kind", "receipt", "issue") switch
        {
            "receipt" => Receipt,
            "issue" => Issue,
            _ => throw new InvalidParameterException("kind", "is required (receipt or issue).")
        };

        /// <summary>FROM clause with the joins every order query needs (aliases: o, p, w, emp).</summary>
        private static string OrderFrom(OrderKind k) => $"""
            "{k.Table}" o
            LEFT JOIN "{k.PartnerTable}" p ON p."{k.PartnerKey}" = o."{k.PartnerFk}"
            LEFT JOIN "Warehouses" w ON w."WarehouseId" = o."WarehouseId"
            LEFT JOIN "Employees" emp ON emp."EmployeeId" = o."EmployeeId"
            """;

        /// <summary>WHERE conditions shared by SearchOrders and OrderStatistics. Entry filters use EXISTS so an order appears once.</summary>
        private string OrderWhere(OrderKind k, OrderFilter f, ReportParams p)
        {
            var conditions = new List<string> { "TRUE" };

            if (Text(f.OrderId) is { } orderId)
            {
                conditions.Add($"o.\"{k.Id}\" ILIKE {p.Add(ReportSql.Contains(orderId))}");
            }
            if (Text(f.Partner) is { } partner)
            {
                var param = p.Add(ReportSql.Contains(partner));
                conditions.Add($"(p.\"{k.PartnerName}\" ILIKE {param} OR o.\"{k.PartnerFk}\" ILIKE {param})");
            }
            if (Text(f.Warehouse) is { } warehouse)
            {
                var param = p.Add(ReportSql.Contains(warehouse));
                conditions.Add($"(w.\"WarehouseName\" ILIKE {param} OR o.\"WarehouseId\" ILIKE {param})");
            }
            if (ManyOf(f.Status, "status", OrderStatuses) is { } statuses)
            {
                conditions.Add($"o.\"{k.Status}\" = ANY({p.Add(statuses)})");
            }
            if (f.From is { } from)
            {
                conditions.Add($"o.\"{k.Date}\" >= {p.Add(StartOf(from))}");
            }
            if (f.To is { } to)
            {
                conditions.Add($"o.\"{k.Date}\" < {p.Add(StartOfNextDay(to))}");
            }

            var entry = new List<string>();
            if (Text(f.PurchaseOrder) is { } po)
            {
                entry.Add($"fe.\"PurchaseOrderNumber\" ILIKE {p.Add(ReportSql.Contains(po))}");
            }
            if (Text(f.Material) is { } material)
            {
                var param = p.Add(ReportSql.Contains(material));
                entry.Add($"(fe.\"MaterialId\" ILIKE {param} OR fe.\"MaterialName\" ILIKE {param} OR fm.\"MaterialName\" ILIKE {param})");
            }
            if (Text(f.LotNumber) is { } lot)
            {
                var param = p.Add(ReportSql.Contains(lot));
                entry.Add(k == Receipt
                    ? $"fe.\"LotNumber\" ILIKE {param}"
                    : $"EXISTS (SELECT 1 FROM \"IssueLots\" il WHERE il.\"InventoryIssueEntryId\" = fe.\"InventoryIssueEntryId\" AND il.\"MaterialLotId\" ILIKE {param})");
            }
            if (entry.Count > 0)
            {
                conditions.Add($"""
                    EXISTS (SELECT 1 FROM "{k.EntryTable}" fe LEFT JOIN "Materials" fm ON fm."MaterialId" = fe."MaterialId"
                            WHERE fe."{k.EntryFk}" = o."{k.Id}" AND {string.Join(" AND ", entry)})
                    """);
            }

            conditions.Add("TRUE" + WarehouseScope("o.\"WarehouseId\"", p));
            return string.Join(" AND ", conditions);
        }

        public Task<ReportPageDTO<OrderRowDTO>> SearchOrdersAsync(OrderFilter filter, int? limit, CancellationToken ct)
        {
            var k = KindOf(filter.Kind);
            var take = Limit(limit, 20, 50);

            return _db.RunAsync(async session =>
            {
                var p = new ReportParams();
                var where = OrderWhere(k, filter, p);
                var sql = $"""
                    SELECT o."{k.Id}" AS order_id, o."{k.Date}" AS order_date, o."{k.Status}" AS status,
                           p."{k.PartnerName}" AS partner, w."WarehouseName" AS warehouse, emp."EmployeeName" AS employee,
                           count(*) OVER () AS total_matched
                    FROM {OrderFrom(k)}
                    WHERE {where}
                    ORDER BY o."{k.Date}" DESC, o."{k.Id}"
                    LIMIT {take + 1}
                    """;
                return Page(await session.QueryAsync<OrderRowDTO>(sql, p, ct), take);
            }, ct);
        }

        public Task<OrderStatisticsDTO> OrderStatisticsAsync(OrderFilter filter, string? groupBy, CancellationToken ct)
        {
            var k = KindOf(filter.Kind);
            var group = OneOf(groupBy, "groupBy", "material", "partner", "warehouse", "month", "status")
                        ?? throw new InvalidParameterException("groupBy", "is required (material, partner, warehouse, month or status).");

            // The key expression and its output name come from this fixed list.
            string? key = group switch
            {
                "partner" => $"p.\"{k.PartnerName}\"",
                "warehouse" => "w.\"WarehouseName\"",
                "month" => $"to_char(o.\"{k.Date}\", 'YYYY-MM')",
                "status" => $"o.\"{k.Status}\"",
                _ => null
            };
            var keySelect = key is null ? "" : $"{key} AS {group}, ";
            var keyGroup = key is null ? "" : $"{key}, ";

            return _db.RunAsync(async session =>
            {
                // 1. Quantities per key, material and unit. Entries are joined, so orders without lines do not appear here.
                var p = new ReportParams();
                var where = OrderWhere(k, filter, p);
                var rowsSql = $"""
                    WITH {ReportSql.MaterialUnitCte}
                    SELECT {keySelect}e."MaterialId" AS material_id,
                           COALESCE(m."MaterialName", e."MaterialName") AS material_name,
                           u.unit,
                           count(DISTINCT o."{k.Id}") AS order_count,
                           COALESCE(sum(e."{k.EntryQuantity}"), 0) AS total_quantity,
                           count(*) OVER () AS total_matched
                    FROM {OrderFrom(k)}
                    JOIN "{k.EntryTable}" e ON e."{k.EntryFk}" = o."{k.Id}"
                    LEFT JOIN "Materials" m ON m."MaterialId" = e."MaterialId"
                    LEFT JOIN mat_unit u ON u."MaterialId" = e."MaterialId"
                    WHERE {where}
                    GROUP BY {keyGroup}e."MaterialId", COALESCE(m."MaterialName", e."MaterialName"), u.unit
                    ORDER BY total_quantity DESC, e."MaterialId"
                    LIMIT 201
                    """;
                var rows = await session.QueryAsync<OrderStatisticsRowDTO>(rowsSql, p, ct);

                // 2. Order counts as a separate query with LEFT JOIN, so orders without lines are counted
                //    and one order is not counted once per material.
                var p2 = new ReportParams();
                var where2 = OrderWhere(k, filter, p2);
                var totalsSql = $"""
                    SELECT {keySelect}count(DISTINCT o."{k.Id}") AS order_count
                    FROM {OrderFrom(k)}
                    LEFT JOIN "{k.EntryTable}" e ON e."{k.EntryFk}" = o."{k.Id}"
                    WHERE {where2}
                    {(key is null ? "" : $"GROUP BY {key} ORDER BY order_count DESC, {key}")}
                    LIMIT 200
                    """;
                var totals = await session.QueryAsync<OrderTotalDTO>(totalsSql, p2, ct);

                return new OrderStatisticsDTO
                {
                    TotalQuantityMeans = k.QuantityMeans,
                    OrderTotals = totals,
                    Truncated = rows.Count > 200,
                    Rows = rows.Take(200).ToList()
                };
            }, ct);
        }
    }
}
