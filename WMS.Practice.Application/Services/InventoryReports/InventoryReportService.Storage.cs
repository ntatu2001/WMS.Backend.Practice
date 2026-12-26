namespace WMS.Practice.Application.Services.InventoryReports
{
    public partial class InventoryReportService
    {
        public Task<WarehouseSummaryDTO> WarehouseSummaryAsync(string? warehouseId, CancellationToken ct)
        {
            return _db.RunAsync(async session =>
            {
                var wanted = Text(warehouseId) is { } id ? await ResolveWarehouseAsync(session, id, ct) : null;

                var p = new ReportParams();
                var where = "TRUE";
                if (wanted is not null)
                {
                    where += $" AND w.\"WarehouseId\" = {p.Add(wanted)}";
                }
                where += WarehouseScope("w.\"WarehouseId\"", p);

                // Lots and materials are counted from sub-lots with stock: a lot can sit in several locations.
                var sql = $"""
                    WITH {ReportSql.LocationCtes()},
                    wh_stock AS (
                        SELECT l."WarehouseId",
                               count(DISTINCT sl."LotNumber") AS lot_count,
                               count(DISTINCT ml."MaterialId") AS material_count
                        FROM "MaterialSubLots" sl
                        JOIN "MaterialLots" ml ON ml."LotNumber" = sl."LotNumber"
                        JOIN "Locations" l ON l."LocationId" = sl."LocationId"
                        WHERE sl."ExistingQuantity" > 0
                        GROUP BY l."WarehouseId")
                    SELECT w."WarehouseId" AS warehouse_id,
                           w."WarehouseName" AS warehouse_name,
                           count(ls.location_id) AS location_count,
                           count(*) FILTER (WHERE ls.status = 'empty') AS empty_locations,
                           count(*) FILTER (WHERE ls.status = 'occupied') AS occupied_locations,
                           count(*) FILTER (WHERE ls.status = 'full') AS full_locations,
                           count(*) FILTER (WHERE ls.location_id IS NOT NULL AND ls.max_volume IS NULL) AS locations_without_dimensions,
                           round((sum(ls.used_volume) FILTER (WHERE ls.max_volume IS NOT NULL)
                                  * 100 / NULLIF(sum(ls.max_volume) FILTER (WHERE ls.max_volume IS NOT NULL), 0))::numeric, 2) AS fill_rate_percent,
                           COALESCE(max(ws.lot_count), 0) AS lot_count,
                           COALESCE(max(ws.material_count), 0) AS material_count
                    FROM "Warehouses" w
                    LEFT JOIN loc_status ls ON ls.warehouse_id = w."WarehouseId"
                    LEFT JOIN wh_stock ws ON ws."WarehouseId" = w."WarehouseId"
                    WHERE {where}
                    GROUP BY w."WarehouseId", w."WarehouseName"
                    ORDER BY w."WarehouseId"
                    LIMIT 51
                    """;
                var rows = await session.QueryAsync<WarehouseSummaryRowDTO>(sql, p, ct);
                return new WarehouseSummaryDTO { Truncated = rows.Count > 50, Rows = rows.Take(50).ToList() };
            }, ct);
        }

        public Task<ReportPageDTO<LocationRowDTO>> SearchLocationsAsync(SearchLocationsFilter f, CancellationToken ct)
        {
            var take = Limit(f.Limit, 20, 50);
            var status = OneOf(f.Status, "status", "empty", "occupied", "full");
            var problem = OneOf(f.Problem, "problem", "missing_dimensions", "over_capacity");
            if (f.MinRate is < 0) throw new InvalidParameterException("minRate", "must be 0 or greater.");
            if (f.MaxRate is < 0) throw new InvalidParameterException("maxRate", "must be 0 or greater.");
            if (f.MinLots is < 1) throw new InvalidParameterException("minLots", "must be 1 or greater.");

            return _db.RunAsync(async session =>
            {
                var warehouse = Text(f.WarehouseId) is { } id ? await ResolveWarehouseAsync(session, id, ct) : null;

                var p = new ReportParams();
                var where = new List<string> { "TRUE" };
                if (warehouse is not null) where.Add($"warehouse_id = {p.Add(warehouse)}");
                if (Text(f.LocationPrefix) is { } prefix)
                {
                    where.Add(await LocationPrefixConditionAsync(session, prefix, "location_id", warehouse, p, ct));
                }
                if (status is not null) where.Add($"status = {p.Add(status)}");
                if (f.MinRate is { } min) where.Add($"fill_rate >= {p.Add(min)}");
                if (f.MaxRate is { } max) where.Add($"fill_rate <= {p.Add(max)}");
                if (f.MinLots is { } lots) where.Add($"lot_count >= {p.Add(lots)}");
                if (problem == "missing_dimensions") where.Add("max_volume IS NULL");
                if (problem == "over_capacity") where.Add("fill_rate > 100");
                where.Add("TRUE" + WarehouseScope("warehouse_id", p));

                var sql = $"""
                    WITH {ReportSql.LocationCtes()}
                    SELECT location_id, warehouse_id, status,
                           round(fill_rate::numeric, 1) AS fill_rate_percent,
                           lot_count, max_volume, sublots_without_volume,
                           count(*) OVER () AS total_matched
                    FROM loc_status
                    WHERE {string.Join(" AND ", where)}
                    ORDER BY location_id COLLATE "C"
                    LIMIT {take + 1}
                    """;
                return Page(await session.QueryAsync<LocationRowDTO>(sql, p, ct), take);
            }, ct);
        }
    }
}
