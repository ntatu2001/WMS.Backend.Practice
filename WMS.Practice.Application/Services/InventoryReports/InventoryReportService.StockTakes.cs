namespace WMS.Practice.Application.Services.InventoryReports
{
    public partial class InventoryReportService
    {
        public Task<StockTakeReportDTO> SearchStockTakesAsync(StockTakeFilter f, CancellationToken ct)
        {
            var take = Limit(f.Limit, 20, 50);
            var statuses = ManyOf(f.Status, "status", StockTakeStatuses);
            var type = OneOf(f.Type, "type", "Periodic", "Continuous", "Cycle", "Random");
            var reason = OneOf(f.Reason, "reason", "Damaged", "Expired", "Missing", "Overstock", "Understock", "Recount", "QualityReassessment");
            DateRange(f.From, f.To);

            return _db.RunAsync(async session =>
            {
                var warehouse = Text(f.WarehouseId) is { } w ? await ResolveWarehouseAsync(session, w, ct) : null;
                var lot = Text(f.LotNumber) is { } l ? await ResolveLotAsync(session, l, ct) : null;

                var p = new ReportParams();
                var where = new List<string> { "TRUE" };
                if (warehouse is not null) where.Add($"st.\"WarehouseId\" = {p.Add(warehouse)}");
                if (lot is not null) where.Add($"st.\"LotNumber\" = {p.Add(lot)}");
                if (statuses is not null) where.Add($"st.\"Status\" = ANY({p.Add(statuses)})");
                if (type is not null) where.Add($"st.\"Type\" = {p.Add(type)}");
                if (reason is not null) where.Add($"st.\"Reason\" = {p.Add(reason)}");
                if (f.From is { } from) where.Add($"st.\"AdjustmentDate\" >= {p.Add(StartOf(from))}");
                if (f.To is { } to) where.Add($"st.\"AdjustmentDate\" < {p.Add(StartOfNextDay(to))}");
                where.Add("TRUE" + WarehouseScope("st.\"WarehouseId\"", p));

                const string from_ = """
                    FROM "StockTakes" st
                    JOIN "MaterialLots" ml ON ml."LotNumber" = st."LotNumber"
                    LEFT JOIN "Materials" m ON m."MaterialId" = ml."MaterialId"
                    LEFT JOIN mat_unit u ON u."MaterialId" = ml."MaterialId"
                    LEFT JOIN "Employees" emp ON emp."EmployeeId" = st."EmployeeId"
                    """;
                var whereSql = string.Join(" AND ", where);

                var rowsSql = $"""
                    WITH {ReportSql.MaterialUnitCte}
                    SELECT st."StockTakeId" AS stock_take_id, st."AdjustmentDate" AS date, st."WarehouseId" AS warehouse_id,
                           st."LotNumber" AS lot_number, m."MaterialName" AS material_name, u.unit,
                           st."PreviousQuantity" AS before, st."AdjustedQuantity" AS after,
                           st."AdjustedQuantity" - st."PreviousQuantity" AS difference,
                           st."Reason" AS reason, st."Status" AS status, st."Type" AS type, st."Note" AS note,
                           emp."EmployeeName" AS employee,
                           (SELECT string_agg(ssl."LocationId" || ': ' || ssl."QuantityDifference"::text, '; ' ORDER BY ssl."LocationId" COLLATE "C")
                            FROM "StockTakeSubLots" ssl WHERE ssl."StockTakeId" = st."StockTakeId") AS difference_by_location,
                           count(*) OVER () AS total_matched
                    {from_}
                    WHERE {whereSql}
                    ORDER BY st."AdjustmentDate" DESC, st."StockTakeId"
                    LIMIT {take + 1}
                    """;
                var rows = await session.QueryAsync<StockTakeReportRowDTO>(rowsSql, p, ct);

                // Same filters again (fresh parameter list) for the totals.
                var p2 = new ReportParams();
                var where2 = new List<string> { "TRUE" };
                if (warehouse is not null) where2.Add($"st.\"WarehouseId\" = {p2.Add(warehouse)}");
                if (lot is not null) where2.Add($"st.\"LotNumber\" = {p2.Add(lot)}");
                if (statuses is not null) where2.Add($"st.\"Status\" = ANY({p2.Add(statuses)})");
                if (type is not null) where2.Add($"st.\"Type\" = {p2.Add(type)}");
                if (reason is not null) where2.Add($"st.\"Reason\" = {p2.Add(reason)}");
                if (f.From is { } from2) where2.Add($"st.\"AdjustmentDate\" >= {p2.Add(StartOf(from2))}");
                if (f.To is { } to2) where2.Add($"st.\"AdjustmentDate\" < {p2.Add(StartOfNextDay(to2))}");
                where2.Add("TRUE" + WarehouseScope("st.\"WarehouseId\"", p2));

                var totalsSql = $"""
                    WITH {ReportSql.MaterialUnitCte}
                    SELECT st."Status" AS status, st."Reason" AS reason, m."MaterialName" AS material_name, u.unit,
                           count(*) AS stock_take_count,
                           sum(st."AdjustedQuantity" - st."PreviousQuantity") AS total_difference
                    {from_}
                    WHERE {string.Join(" AND ", where2)}
                    GROUP BY st."Status", st."Reason", m."MaterialName", u.unit
                    ORDER BY stock_take_count DESC, m."MaterialName", st."Status", st."Reason"
                    LIMIT 200
                    """;
                var totals = await session.QueryAsync<StockTakeTotalDTO>(totalsSql, p2, ct);

                var page = Page(rows, take);
                return new StockTakeReportDTO { TotalMatched = page.TotalMatched, Truncated = page.Truncated, Rows = page.Rows, Totals = totals };
            }, ct);
        }

        public Task<LocationHistoryDTO> LocationHistoryAsync(string? locationId, DateOnly? from, DateOnly? to, int? limit, CancellationToken ct)
        {
            if (Text(locationId) is not { } id) throw new InvalidParameterException("locationId", "is required.");
            var take = Limit(limit, 20, 50);
            DateRange(from, to);

            return _db.RunAsync(async session =>
            {
                var location = await ResolveLocationAsync(session, id, ct);

                string Where(ReportParams p)
                {
                    var w = $"h.\"LocationId\" = {p.Add(location)}";
                    if (from is { } f) w += $" AND h.\"EventDate\" >= {p.Add(StartOf(f))}";
                    if (to is { } t) w += $" AND h.\"EventDate\" < {p.Add(StartOfNextDay(t))}";
                    return w;
                }

                const string from_ = """
                    FROM "StockLocationHistories" h
                    JOIN "MaterialLots" ml ON ml."LotNumber" = h."LotNumber"
                    LEFT JOIN "Materials" m ON m."MaterialId" = ml."MaterialId"
                    LEFT JOIN mat_unit u ON u."MaterialId" = ml."MaterialId"
                    """;

                var p1 = new ReportParams();
                var events = await session.QueryAsync<LocationHistoryEventRow>($"""
                    WITH {ReportSql.MaterialUnitCte}
                    SELECT h."EventDate" AS time, h."MovementType" AS movement, h."Quantity" AS quantity, u.unit,
                           h."LotNumber" AS lot_number, m."MaterialName" AS material_name, count(*) OVER () AS total_matched
                    {from_}
                    WHERE {Where(p1)}
                    ORDER BY h."EventDate" DESC, h."Id" DESC
                    LIMIT {take + 1}
                    """, p1, ct);

                var p2 = new ReportParams();
                var totals = await session.QueryAsync<LocationHistoryTotalDTO>($"""
                    WITH {ReportSql.MaterialUnitCte}
                    SELECT h."MovementType" AS movement, m."MaterialName" AS material_name, u.unit,
                           count(*) AS event_count, sum(h."Quantity") AS total_quantity
                    {from_}
                    WHERE {Where(p2)}
                    GROUP BY h."MovementType", m."MaterialName", u.unit
                    ORDER BY event_count DESC, m."MaterialName"
                    LIMIT 50
                    """, p2, ct);

                var page = Page(events, take);
                return new LocationHistoryDTO
                {
                    LocationId = location,
                    TotalMatched = page.TotalMatched,
                    Truncated = page.Truncated,
                    Events = page.Rows.Select(e => new LocationHistoryEventDTO
                    {
                        Time = e.Time, Movement = e.Movement, Quantity = e.Quantity, Unit = e.Unit,
                        LotNumber = e.LotNumber, MaterialName = e.MaterialName
                    }).ToList(),
                    Totals = totals
                };
            }, ct);
        }

        private class LocationHistoryEventRow : CountedRow
        {
            public DateTime Time { get; set; }
            public string Movement { get; set; } = "";
            public double Quantity { get; set; }
            public string? Unit { get; set; }
            public string LotNumber { get; set; } = "";
            public string? MaterialName { get; set; }
        }
    }
}
