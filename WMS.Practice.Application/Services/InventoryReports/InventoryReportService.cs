namespace WMS.Practice.Application.Services.InventoryReports
{
    /// <summary>
    /// Shared plumbing of the report queries (validation, id resolution, scope). The queries themselves
    /// are in the InventoryReportService.*.cs files. All SQL runs through <see cref="IReportDb"/>.
    /// </summary>
    public partial class InventoryReportService : IInventoryReportService
    {
        private readonly IReportDb _db;
        private readonly IWarehouseAccessPolicy _access;

        public InventoryReportService(IReportDb db, IWarehouseAccessPolicy access)
        {
            _db = db;
            _access = access;
        }

        // ---- validation -------------------------------------------------------------------------

        private static readonly string[] LotStatuses = { "Pending", "InProgress", "Done", "Cancelled", "HoldOn", "IsBlocked" };
        private static readonly string[] OrderStatuses = { "Pending", "Suspended", "InProgress", "Done", "Cancelled" };
        private static readonly string[] StockTakeStatuses = { "Pending", "Suspended", "InProgress", "Done", "Cancelled", "Blocked" };

        /// <summary>Returns the canonical spelling of <paramref name="value"/> from a fixed list, or null when it is empty.</summary>
        private static string? OneOf(string? value, string parameter, params string[] allowed)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var match = allowed.FirstOrDefault(a => a.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));
            return match ?? throw new InvalidParameterException(parameter, $"'{value}' is not valid. Allowed values: {string.Join(", ", allowed)}.");
        }

        private static string[]? ManyOf(IReadOnlyList<string>? values, string parameter, string[] allowed)
        {
            var list = (values ?? Array.Empty<string>())
                .SelectMany(v => (v ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Select(v => OneOf(v, parameter, allowed)!)
                .Distinct()
                .ToArray();
            return list.Length == 0 ? null : list;
        }

        private static int Limit(int? value, int defaultValue, int max)
        {
            if (value is null)
            {
                return defaultValue;
            }
            if (value < 1)
            {
                throw new InvalidParameterException("limit", "must be at least 1.");
            }
            return Math.Min(value.Value, max);
        }

        private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static void DateRange(DateOnly? from, DateOnly? to)
        {
            if (from is not null && to is not null && from > to)
            {
                throw new InvalidParameterException("from", "must not be later than 'to'.");
            }
        }

        // ---- exact ids: case-insensitive, 404 when unknown, stored spelling returned ------------

        private async Task<string> ResolveAsync(ReportSession session, string table, string column, string value, string label, CancellationToken ct)
        {
            // table and column are fixed names from the call sites, never request text.
            var p = new ReportParams();
            var sql = $"SELECT \"{column}\" AS value FROM \"{table}\" WHERE lower(\"{column}\") = lower({p.Add(value)})";
            if (table == "Warehouses")
            {
                sql += WarehouseScope($"\"{column}\"", p);
            }
            sql += " LIMIT 1";

            var rows = await session.QueryAsync<ScalarText>(sql, p, ct);
            return rows.FirstOrDefault()?.Value ?? throw new EntityNotFoundException($"{label} {value} not found");
        }

        private Task<string> ResolveWarehouseAsync(ReportSession s, string id, CancellationToken ct) => ResolveAsync(s, "Warehouses", "WarehouseId", id, "Warehouse", ct);
        private Task<string> ResolveMaterialAsync(ReportSession s, string id, CancellationToken ct) => ResolveAsync(s, "Materials", "MaterialId", id, "Material", ct);
        private Task<string> ResolveLotAsync(ReportSession s, string id, CancellationToken ct) => ResolveAsync(s, "MaterialLots", "LotNumber", id, "Lot", ct);
        private Task<string> ResolveLocationAsync(ReportSession s, string id, CancellationToken ct) => ResolveAsync(s, "Locations", "LocationId", id, "Location", ct);

        /// <summary>
        /// SQL for a location prefix: the location itself and everything below it (BTP01.1.1 matches BTP01.1.1.*
        /// but not BTP01.1.10). Returns the condition and adds its parameters. Throws 404 when nothing matches.
        /// </summary>
        private static async Task<string> LocationPrefixConditionAsync(
            ReportSession session, string prefix, string column, string? warehouseId, ReportParams p, CancellationToken ct)
        {
            var escaped = ReportSql.EscapeLike(prefix);
            var exact = p.Add(escaped);
            var below = p.Add(escaped + ".%");
            var condition = $"({column} ILIKE {exact} OR {column} ILIKE {below})";

            var check = new ReportParams();
            var checkSql = $"SELECT 1 AS value FROM \"Locations\" WHERE (\"LocationId\" ILIKE {check.Add(escaped)} OR \"LocationId\" ILIKE {check.Add(escaped + ".%")})";
            if (warehouseId is not null)
            {
                checkSql += $" AND \"WarehouseId\" = {check.Add(warehouseId)}";
            }
            if ((await session.QueryAsync<ScalarInt>(checkSql + " LIMIT 1", check, ct)).Count == 0)
            {
                throw new EntityNotFoundException($"Location {prefix} not found");
            }

            return condition;
        }

        /// <summary>Appends the warehouse restriction from <see cref="IWarehouseAccessPolicy"/> (nothing when unrestricted).</summary>
        private string WarehouseScope(string column, ReportParams p)
        {
            var allowed = _access.AllowedWarehouseIds();
            return allowed is null ? "" : $" AND {column} = ANY({p.Add(allowed.ToArray())})";
        }

        // ---- list helper -------------------------------------------------------------------------

        private static ReportPageDTO<T> Page<T>(List<T> fetched, int limit) where T : CountedRow
        {
            var truncated = fetched.Count > limit;
            return new ReportPageDTO<T>
            {
                TotalMatched = fetched.Count == 0 ? 0 : fetched[0].TotalMatched,
                Truncated = truncated,
                Rows = truncated ? fetched.Take(limit).ToList() : fetched
            };
        }

        private static DateTime StartOf(DateOnly d) => d.ToDateTime(TimeOnly.MinValue);
        private static DateTime StartOfNextDay(DateOnly d) => d.AddDays(1).ToDateTime(TimeOnly.MinValue);

        private class ScalarText { public string? Value { get; set; } }
        private class ScalarInt { public int Value { get; set; } }
    }
}
