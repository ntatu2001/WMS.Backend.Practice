namespace WMS.Practice.Application.DTOs.InventoryReportDTOs
{
    public class OrderRowDTO : CountedRow
    {
        public string OrderId { get; set; } = "";
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = "";
        public string? Partner { get; set; }
        public string? Warehouse { get; set; }
        public string? Employee { get; set; }
    }

    /// <summary>One group of <c>OrderStatistics</c>. Only the key field named by <c>groupBy</c> is serialised.</summary>
    public class OrderTotalDTO
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Partner { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Warehouse { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Month { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Status { get; set; }
        public long OrderCount { get; set; }
    }

    public class OrderStatisticsRowDTO : CountedRow
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Partner { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Warehouse { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Month { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Status { get; set; }
        public string MaterialId { get; set; } = "";
        public string MaterialName { get; set; } = "";
        public string? Unit { get; set; }
        public long OrderCount { get; set; }
        public double TotalQuantity { get; set; }
    }

    public class OrderStatisticsDTO
    {
        public string TotalQuantityMeans { get; set; } = "";
        public List<OrderTotalDTO> OrderTotals { get; set; } = new();
        public bool Truncated { get; set; }
        public List<OrderStatisticsRowDTO> Rows { get; set; } = new();
    }
}
