namespace WMS.Practice.Application.Services.InventoryReports
{
    public partial class InventoryReportService
    {
        public Task<MovementReportDTO> MovementReportAsync(MovementReportFilter f, CancellationToken ct)
        {
            if (f.From is null) throw new InvalidParameterException("from", "is required (YYYY-MM-DD).");
            if (f.To is null) throw new InvalidParameterException("to", "is required (YYYY-MM-DD).");
            if (f.From > f.To) throw new InvalidParameterException("from", "must not be later than 'to'.");
            var from = f.From.Value;
            var to = f.To.Value;
            var group = OneOf(f.GroupBy, "groupBy", "material", "warehouse", "lot") ?? "material";

            // Key columns of the grouping. Column lists are fixed; they appear on both sides of the full outer join.
            var keys = group switch
            {
                "warehouse" => new[] { "warehouse_id", "material_id" },
                "lot" => new[] { "lot_number", "material_id" },
                _ => new[] { "material_id" }
            };
            var logKeyExpr = new Dictionary<string, string>
            {
                ["material_id"] = "material_id", ["warehouse_id"] = "warehouse_id", ["lot_number"] = "lot_number"
            };
            var stockKeyExpr = new Dictionary<string, string>
            {
                ["material_id"] = "ml.\"MaterialId\"", ["warehouse_id"] = "l.\"WarehouseId\"", ["lot_number"] = "sl.\"LotNumber\""
            };
            var keyList = string.Join(", ", keys);

            return _db.RunAsync(async session =>
            {
                var warehouse = Text(f.WarehouseId) is { } w ? await ResolveWarehouseAsync(session, w, ct) : null;
                var material = Text(f.MaterialId) is { } m ? await ResolveMaterialAsync(session, m, ct) : null;

                var p = new ReportParams();
                var fromParam = p.Add(StartOf(from));
                var toParam = p.Add(StartOfNextDay(to));
                var inPeriod = $"td >= {fromParam} AND td < {toParam}";

                var logWhere = "TRUE";
                var stockWhere = "sl.\"ExistingQuantity\" <> 0";
                if (warehouse is not null)
                {
                    var wp = p.Add(warehouse);
                    logWhere += $" AND lg.\"WarehouseId\" = {wp}";
                    stockWhere += $" AND l.\"WarehouseId\" = {wp}";
                }
                if (material is not null)
                {
                    var mp = p.Add(material);
                    logWhere += $" AND ml.\"MaterialId\" = {mp}";
                    stockWhere += $" AND ml.\"MaterialId\" = {mp}";
                }
                logWhere += WarehouseScope("lg.\"WarehouseId\"", p);
                stockWhere += WarehouseScope("l.\"WarehouseId\"", p);

                // Signed change: issues are negative (older data may be stored positive), receipts positive,
                // anything else (adjustments) as stored.
                var sql = $"""
                    WITH {ReportSql.MaterialUnitCte},
                    logs AS (
                        SELECT ml."MaterialId" AS material_id, lg."WarehouseId" AS warehouse_id, lg."LotNumber" AS lot_number,
                               lg."TransactionDate" AS td, lg."TransactionType" AS tt,
                               CASE lg."TransactionType"
                                    WHEN 'Issue' THEN -abs(lg."ChangedQuantity")
                                    WHEN 'Receipt' THEN abs(lg."ChangedQuantity")
                                    ELSE lg."ChangedQuantity" END AS chg
                        FROM "InventoryLogs" lg
                        JOIN "MaterialLots" ml ON ml."LotNumber" = lg."LotNumber"
                        WHERE {logWhere}),
                    log_side AS (
                        SELECT {keyList},
                               COALESCE(sum(chg) FILTER (WHERE td < {fromParam}), 0) AS opening,
                               COALESCE(sum(chg) FILTER (WHERE tt = 'Receipt' AND {inPeriod}), 0) AS received,
                               COALESCE(-sum(chg) FILTER (WHERE tt = 'Issue' AND {inPeriod}), 0) AS issued,
                               COALESCE(sum(chg) FILTER (WHERE tt NOT IN ('Receipt', 'Issue') AND {inPeriod}), 0) AS adjusted,
                               COALESCE(sum(chg), 0) AS from_logs
                        FROM logs
                        GROUP BY {keyList}),
                    stock_side AS (
                        SELECT {string.Join(", ", keys.Select(k => $"{stockKeyExpr[k]} AS {k}"))},
                               sum(sl."ExistingQuantity") AS current_stock
                        FROM "MaterialSubLots" sl
                        JOIN "MaterialLots" ml ON ml."LotNumber" = sl."LotNumber"
                        JOIN "Locations" l ON l."LocationId" = sl."LocationId"
                        WHERE {stockWhere}
                        GROUP BY {string.Join(", ", keys.Select(k => stockKeyExpr[k]))}),
                    combined AS (
                        SELECT {keyList},
                               COALESCE(ls.opening, 0) AS opening, COALESCE(ls.received, 0) AS received,
                               COALESCE(ls.issued, 0) AS issued, COALESCE(ls.adjusted, 0) AS adjusted,
                               COALESCE(ls.from_logs, 0) AS from_logs, COALESCE(ss.current_stock, 0) AS current_stock
                        FROM log_side ls
                        FULL OUTER JOIN stock_side ss USING ({keyList})),
                    result AS (
                        SELECT c.*,
                               c.opening + c.received - c.issued + c.adjusted AS closing,
                               abs(c.from_logs - c.current_stock) < 0.000001 AS reconciled
                        FROM combined c
                        WHERE NOT (abs(c.opening) < 0.000001 AND abs(c.received) < 0.000001 AND abs(c.issued) < 0.000001
                                   AND abs(c.adjusted) < 0.000001 AND abs(c.current_stock) < 0.000001))
                    SELECT {string.Join(", ", keys.Select(k => $"r.{k}"))},
                           mt."MaterialName" AS material_name, u.unit,
                           r.opening, r.received, r.issued, r.adjusted, r.closing, r.current_stock, r.reconciled,
                           count(*) OVER () AS total_matched,
                           bool_and(r.reconciled) OVER () AS all_reconciled
                    FROM result r
                    LEFT JOIN "Materials" mt ON mt."MaterialId" = r.material_id
                    LEFT JOIN mat_unit u ON u."MaterialId" = r.material_id
                    ORDER BY r.issued DESC, r.received DESC, {string.Join(", ", keys.Select(k => $"r.{k}"))}
                    LIMIT 201
                    """;
                var rows = await session.QueryAsync<MovementRowDTO>(sql, p, ct);

                return new MovementReportDTO
                {
                    From = ReportSql.ToSqlDate(from),
                    To = ReportSql.ToSqlDate(to),
                    Reconciled = rows.Count == 0 || rows[0].AllReconciled,
                    TotalMatched = rows.Count == 0 ? 0 : rows[0].TotalMatched,
                    Truncated = rows.Count > 200,
                    Rows = rows.Take(200).ToList()
                };
            }, ct);
        }
    }
}
