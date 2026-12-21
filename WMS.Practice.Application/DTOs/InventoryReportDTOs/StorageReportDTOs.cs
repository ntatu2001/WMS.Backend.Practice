namespace WMS.Practice.Application.DTOs.InventoryReportDTOs
{
    public class WarehouseSummaryRowDTO
    {
        public string WarehouseId { get; set; } = "";
        public string WarehouseName { get; set; } = "";
        public long LocationCount { get; set; }
        public long EmptyLocations { get; set; }
        public long OccupiedLocations { get; set; }
        public long FullLocations { get; set; }
        public long LocationsWithoutDimensions { get; set; }
        public double? FillRatePercent { get; set; }
        public long LotCount { get; set; }
        public long MaterialCount { get; set; }
    }

    public class WarehouseSummaryDTO
    {
        public List<WarehouseSummaryRowDTO> Rows { get; set; } = new();
        public bool Truncated { get; set; }
    }

    public class LocationRowDTO : CountedRow
    {
        public string LocationId { get; set; } = "";
        public string WarehouseId { get; set; } = "";
        public string Status { get; set; } = "";
        public double? FillRatePercent { get; set; }
        public long LotCount { get; set; }
        public double? MaxVolume { get; set; }
        public long SublotsWithoutVolume { get; set; }
    }

    public class StockRowDTO : CountedRow
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? WarehouseId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? LocationId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? LotNumber { get; set; }
        public string MaterialId { get; set; } = "";
        public string MaterialName { get; set; } = "";
        public string? Unit { get; set; }
        public double TotalQuantity { get; set; }
        public long LotCount { get; set; }
        public long LocationCount { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public double? MinimumStock { get; set; }
    }

    public class LotRowDTO : CountedRow
    {
        public string LotNumber { get; set; } = "";
        public string MaterialId { get; set; } = "";
        public string MaterialName { get; set; } = "";
        public string? Unit { get; set; }
        public string Status { get; set; } = "";
        public double Quantity { get; set; }
        public string? Warehouses { get; set; }
        public DateTime? ReceivedDate { get; set; }
    }
}
