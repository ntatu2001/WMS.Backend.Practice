using System.Globalization;

namespace WMS.Practice.Application.Services.InventoryReports
{
    /// <summary>
    /// SQL building blocks shared by the report queries. Everything spliced into SQL here is a
    /// constant or comes from a fixed list; request values only ever travel as bound parameters.
    /// </summary>
    internal static class ReportSql
    {
        // Numeric text is parsed only when it looks like a number (and is short enough not to overflow),
        // so bad property text yields NULL instead of failing the query.
        private const string NumberPattern = "^[0-9]+([.][0-9]+)?([eE][-+]?[0-9]{1,2})?$";

        public static string ParseNumber(string column) =>
            $"(CASE WHEN length(btrim({column})) <= 30 AND btrim({column}) ~ '{NumberPattern}' THEN btrim({column})::double precision END)";

        /// <summary>Unit of each material: max of the trimmed 'Unit' property, with the text 'None' treated as null.</summary>
        public const string MaterialUnitCte = """
            mat_unit AS (
                SELECT "MaterialId",
                       max(CASE WHEN lower(btrim("PropertyValue")) IN ('', 'none') THEN NULL ELSE btrim("PropertyValue") END) AS unit
                FROM "MaterialProperties"
                WHERE "PropertyName" = 'Unit'
                GROUP BY "MaterialId")
            """;

        /// <summary>Per-location fill rate and status, one row per location (columns in snake_case).</summary>
        public static string LocationCtes() => $"""
            mat_vol AS (
                SELECT "MaterialId",
                       max(CASE WHEN "PropertyName" = 'PacketSize' THEN {ParseNumber("\"PropertyValue\"")} END) AS packet_size,
                       max(CASE WHEN "PropertyName" = 'VolumePacket' THEN {ParseNumber("\"PropertyValue\"")} END) AS volume_packet
                FROM "MaterialProperties"
                WHERE "PropertyName" IN ('PacketSize', 'VolumePacket')
                GROUP BY "MaterialId"),
            loc_dim AS (
                SELECT "LocationId",
                       max(CASE WHEN "PropertyName" = 'Length' THEN {ParseNumber("\"PropertyValue\"")} END)
                     * max(CASE WHEN "PropertyName" = 'Width'  THEN {ParseNumber("\"PropertyValue\"")} END)
                     * max(CASE WHEN "PropertyName" = 'Height' THEN {ParseNumber("\"PropertyValue\"")} END) AS max_volume
                FROM "LocationProperties"
                WHERE "PropertyName" IN ('Length', 'Width', 'Height')
                GROUP BY "LocationId"),
            loc_stock AS (
                SELECT sl."LocationId",
                       count(DISTINCT sl."LotNumber") AS lot_count,
                       sum(CASE WHEN (COALESCE(mv.packet_size, 0) > 0 AND mv.volume_packet IS NOT NULL)
                                THEN sl."ExistingQuantity" / mv.packet_size * mv.volume_packet END) AS used_volume,
                       count(*) FILTER (WHERE NOT (COALESCE(mv.packet_size, 0) > 0 AND mv.volume_packet IS NOT NULL)) AS sublots_without_volume
                FROM "MaterialSubLots" sl
                JOIN "MaterialLots" ml ON ml."LotNumber" = sl."LotNumber"
                LEFT JOIN mat_vol mv ON mv."MaterialId" = ml."MaterialId"
                WHERE sl."ExistingQuantity" > 0
                GROUP BY sl."LocationId"),
            loc AS (
                SELECT l."LocationId" AS location_id,
                       l."WarehouseId" AS warehouse_id,
                       d.max_volume,
                       COALESCE(s.lot_count, 0) AS lot_count,
                       COALESCE(s.used_volume, 0) AS used_volume,
                       COALESCE(s.sublots_without_volume, 0) AS sublots_without_volume,
                       CASE WHEN d.max_volume > 0 THEN COALESCE(s.used_volume, 0) * 100 / d.max_volume END AS fill_rate
                FROM "Locations" l
                LEFT JOIN loc_dim d ON d."LocationId" = l."LocationId"
                LEFT JOIN loc_stock s ON s."LocationId" = l."LocationId"),
            loc_status AS (
                SELECT loc.*,
                       CASE WHEN lot_count = 0 THEN 'empty'
                            WHEN fill_rate >= {LocationFillThresholds.FullPercent.ToString(CultureInfo.InvariantCulture)} THEN 'full'
                            ELSE 'occupied' END AS status
                FROM loc)
            """;

        /// <summary>Escapes \, % and _ so user text is matched literally by ILIKE.</summary>
        public static string EscapeLike(string value) =>
            value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

        public static string Contains(string value) => "%" + EscapeLike(value) + "%";

        public static string ToSqlDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
