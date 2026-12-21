namespace WMS.Practice.Application.Services.InventoryReports
{
    public partial class InventoryReportService
    {
        public Task<ReportPageDTO<StockRowDTO>> StockSummaryAsync(StockSummaryFilter f, CancellationToken ct)
        {
            var group = OneOf(f.GroupBy, "groupBy", "material", "warehouse", "location", "lot") ?? "material";
            var level = OneOf(f.StockLevel, "stockLevel", "out_of_stock", "below_minimum");
            if (level is not null && group != "material")
            {
                throw new InvalidParameterException("stockLevel", "can only be used with groupBy=material.");
            }

            // Fixed list: the key column of the grouping and the name it is returned under.
            var key = group switch
            {
                "warehouse" => "s.\"WarehouseId\"",
                "location" => "s.\"LocationId\"",
                "lot" => "s.\"LotNumber\"",
                _ => null
            };
            var keyAlias = group switch { "warehouse" => "warehouse_id", "location" => "location_id", "lot" => "lot_number", _ => null };

            return _db.RunAsync(async session =>
            {
                var warehouse = Text(f.WarehouseId) is { } w ? await ResolveWarehouseAsync(session, w, ct) : null;
                var material = Text(f.MaterialId) is { } m ? await ResolveMaterialAsync(session, m, ct) : null;

                var p = new ReportParams();

                // Stock = sub-lots with ExistingQuantity > 0, with the warehouse/location filters.
                var stockWhere = new List<string> { "sl.\"ExistingQuantity\" > 0" };
                if (warehouse is not null) stockWhere.Add($"l.\"WarehouseId\" = {p.Add(warehouse)}");
                if (Text(f.LocationPrefix) is { } prefix)
                {
                    stockWhere.Add(await LocationPrefixConditionAsync(session, prefix, "sl.\"LocationId\"", warehouse, p, ct));
                }
                stockWhere.Add("TRUE" + WarehouseScope("l.\"WarehouseId\"", p));

                var materialWhere = new List<string> { "TRUE" };
                if (material is not null) materialWhere.Add($"m.\"MaterialId\" = {p.Add(material)}");
                if (Text(f.MaterialClass) is { } cls)
                {
                    var param = p.Add(ReportSql.Contains(cls));
                    materialWhere.Add($"(m.\"MaterialClassId\" ILIKE {param} OR mc.\"MaterialClassName\" ILIKE {param})");
                }

                // stockLevel keeps materials without stock, so it starts from Materials with a LEFT JOIN.
                var join = level is null ? "JOIN" : "LEFT JOIN";
                var having = level switch
                {
                    "out_of_stock" => "HAVING COALESCE(sum(s.\"ExistingQuantity\"), 0) = 0",
                    "below_minimum" => "HAVING min_stock.value IS NOT NULL AND COALESCE(sum(s.\"ExistingQuantity\"), 0) < min_stock.value",
                    _ => ""
                };
                var minStockJoin = level == "below_minimum" ? $"""
                    LEFT JOIN (SELECT "MaterialId", max({ReportSql.ParseNumber("\"PropertyValue\"")}) AS value
                               FROM "MaterialProperties" WHERE "PropertyName" = 'MinimumStockLevel' GROUP BY "MaterialId") min_stock
                           ON min_stock."MaterialId" = m."MaterialId"
                    """ : "";
                var minStockSelect = level == "below_minimum" ? "min_stock.value AS minimum_stock, " : "";
                var minStockGroup = level == "below_minimum" ? ", min_stock.value" : "";

                var sql = $"""
                    WITH {ReportSql.MaterialUnitCte},
                    stock AS (
                        SELECT sl."LotNumber", sl."LocationId", sl."ExistingQuantity", ml."MaterialId", l."WarehouseId"
                        FROM "MaterialSubLots" sl
                        JOIN "MaterialLots" ml ON ml."LotNumber" = sl."LotNumber"
                        JOIN "Locations" l ON l."LocationId" = sl."LocationId"
                        WHERE {string.Join(" AND ", stockWhere)})
                    SELECT {(key is null ? "" : $"{key} AS {keyAlias}, ")}m."MaterialId" AS material_id, m."MaterialName" AS material_name, u.unit,
                           {minStockSelect}COALESCE(sum(s."ExistingQuantity"), 0) AS total_quantity,
                           count(DISTINCT s."LotNumber") AS lot_count,
                           count(DISTINCT s."LocationId") AS location_count,
                           count(*) OVER () AS total_matched
                    FROM "Materials" m
                    LEFT JOIN "MaterialClasses" mc ON mc."MaterialClassId" = m."MaterialClassId"
                    LEFT JOIN mat_unit u ON u."MaterialId" = m."MaterialId"
                    {minStockJoin}
                    {join} stock s ON s."MaterialId" = m."MaterialId"
                    WHERE {string.Join(" AND ", materialWhere)}
                    GROUP BY {(key is null ? "" : $"{key}, ")}m."MaterialId", m."MaterialName", u.unit{minStockGroup}
                    {having}
                    ORDER BY {(key is null ? "" : $"{key}, ")}total_quantity DESC, m."MaterialId"
                    LIMIT 201
                    """;
                return Page(await session.QueryAsync<StockRowDTO>(sql, p, ct), 200);
            }, ct);
        }

        public Task<ReportPageDTO<LotRowDTO>> FindLotsAsync(FindLotsFilter f, CancellationToken ct)
        {
            var take = Limit(f.Limit, 20, 50);
            var statuses = ManyOf(f.Status, "status", LotStatuses);
            var sort = OneOf(f.Sort, "sort", "oldest", "newest", "quantity_asc", "quantity_desc") ?? "oldest";
            if (f.MaxQuantity is < 0) throw new InvalidParameterException("maxQuantity", "must be 0 or greater.");
            var orderBy = sort switch
            {
                "newest" => "received_date DESC NULLS LAST, ml.\"LotNumber\"",
                "quantity_asc" => "quantity ASC, ml.\"LotNumber\"",
                "quantity_desc" => "quantity DESC, ml.\"LotNumber\"",
                _ => "received_date ASC NULLS LAST, ml.\"LotNumber\""
            };

            return _db.RunAsync(async session =>
            {
                var warehouse = Text(f.WarehouseId) is { } w ? await ResolveWarehouseAsync(session, w, ct) : null;
                var material = Text(f.MaterialId) is { } m ? await ResolveMaterialAsync(session, m, ct) : null;

                var p = new ReportParams();

                // Lot stock = sum of its sub-lots (only those in the warehouse when one is given).
                var subWhere = "TRUE";
                if (warehouse is not null) subWhere += $" AND l.\"WarehouseId\" = {p.Add(warehouse)}";
                subWhere += WarehouseScope("l.\"WarehouseId\"", p);

                var where = new List<string> { "TRUE" };
                if (material is not null) where.Add($"ml.\"MaterialId\" = {p.Add(material)}");
                if (warehouse is not null || _access.AllowedWarehouseIds() is not null) where.Add("ls.lot_number IS NOT NULL");
                if (statuses is not null)
                {
                    var param = p.Add(statuses);
                    where.Add($"(ml.\"LotStatus\" = ANY({param}) OR EXISTS (SELECT 1 FROM \"MaterialSubLots\" x WHERE x.\"LotNumber\" = ml.\"LotNumber\" AND x.\"SubLotStatus\" = ANY({param})))");
                }
                else
                {
                    where.Add("COALESCE(ls.quantity, 0) > 0");
                }
                if (f.MaxQuantity is { } max) where.Add($"COALESCE(ls.quantity, 0) <= {p.Add(max)}");
                if (f.ReceivedBefore is { } before) where.Add($"rd.received_date < {p.Add(StartOf(before))}");
                if (f.NeverIssued == true)
                {
                    where.Add("NOT EXISTS (SELECT 1 FROM \"IssueLots\" il WHERE il.\"MaterialLotId\" = ml.\"LotNumber\" AND il.\"LotStatus\" <> 'Cancelled')");
                }

                var sql = $"""
                    WITH {ReportSql.MaterialUnitCte},
                    ls AS (
                        SELECT sl."LotNumber" AS lot_number,
                               sum(sl."ExistingQuantity") AS quantity,
                               string_agg(DISTINCT l."WarehouseId", ',') AS warehouses
                        FROM "MaterialSubLots" sl
                        JOIN "Locations" l ON l."LocationId" = sl."LocationId"
                        WHERE {subWhere}
                        GROUP BY sl."LotNumber"),
                    rd AS (
                        SELECT e."LotNumber" AS lot_number, min(r."ReceiptDate") AS received_date
                        FROM "InventoryReceiptEntries" e
                        JOIN "InventoryReceipts" r ON r."InventoryReceiptId" = e."InventoryReceiptId"
                        GROUP BY e."LotNumber")
                    SELECT ml."LotNumber" AS lot_number, ml."MaterialId" AS material_id, m."MaterialName" AS material_name, u.unit,
                           ml."LotStatus" AS status, COALESCE(ls.quantity, 0) AS quantity, ls.warehouses,
                           rd.received_date, count(*) OVER () AS total_matched
                    FROM "MaterialLots" ml
                    JOIN "Materials" m ON m."MaterialId" = ml."MaterialId"
                    LEFT JOIN mat_unit u ON u."MaterialId" = ml."MaterialId"
                    LEFT JOIN ls ON ls.lot_number = ml."LotNumber"
                    LEFT JOIN rd ON rd.lot_number = ml."LotNumber"
                    WHERE {string.Join(" AND ", where)}
                    ORDER BY {orderBy}
                    LIMIT {take + 1}
                    """;
                return Page(await session.QueryAsync<LotRowDTO>(sql, p, ct), take);
            }, ct);
        }
    }
}
