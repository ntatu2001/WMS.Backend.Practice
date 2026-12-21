namespace WMS.Practice.Application.DTOs.InventoryReportDTOs
{
    public class MovementRowDTO : CountedRow
    {
        [JsonIgnore]
        public bool AllReconciled { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? WarehouseId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? LotNumber { get; set; }
        public string MaterialId { get; set; } = "";
        public string MaterialName { get; set; } = "";
        public string? Unit { get; set; }
        public double Opening { get; set; }
        public double Received { get; set; }
        public double Issued { get; set; }
        public double Adjusted { get; set; }
        public double Closing { get; set; }
        public double CurrentStock { get; set; }
        public bool Reconciled { get; set; }
    }

    public class MovementReportDTO
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public bool Reconciled { get; set; }
        public bool Truncated { get; set; }
        public long TotalMatched { get; set; }
        public List<MovementRowDTO> Rows { get; set; } = new();
    }
}
