namespace WMS.Practice.Application.DTOs.InventoryReportDTOs
{
    public class StockTakeReportRowDTO : CountedRow
    {
        public string StockTakeId { get; set; } = "";
        public DateTime Date { get; set; }
        public string WarehouseId { get; set; } = "";
        public string LotNumber { get; set; } = "";
        public string? MaterialName { get; set; }
        public string? Unit { get; set; }
        public double Before { get; set; }
        public double After { get; set; }
        public double Difference { get; set; }
        public string Reason { get; set; } = "";
        public string Status { get; set; } = "";
        public string Type { get; set; } = "";
        public string? Note { get; set; }
        public string? Employee { get; set; }
        public string? DifferenceByLocation { get; set; }
    }

    public class StockTakeTotalDTO
    {
        public string Status { get; set; } = "";
        public string Reason { get; set; } = "";
        public string? MaterialName { get; set; }
        public string? Unit { get; set; }
        public long StockTakeCount { get; set; }
        public double TotalDifference { get; set; }
    }

    public class StockTakeReportDTO : ReportPageDTO<StockTakeReportRowDTO>
    {
        public List<StockTakeTotalDTO> Totals { get; set; } = new();
    }

    public class LocationHistoryEventDTO
    {
        public DateTime Time { get; set; }
        public string Movement { get; set; } = "";
        public double Quantity { get; set; }
        public string? Unit { get; set; }
        public string LotNumber { get; set; } = "";
        public string? MaterialName { get; set; }
    }

    public class LocationHistoryTotalDTO
    {
        public string Movement { get; set; } = "";
        public string? MaterialName { get; set; }
        public string? Unit { get; set; }
        public long EventCount { get; set; }
        public double TotalQuantity { get; set; }
    }

    public class LocationHistoryDTO
    {
        public string LocationId { get; set; } = "";
        public long TotalMatched { get; set; }
        public bool Truncated { get; set; }
        public List<LocationHistoryEventDTO> Events { get; set; } = new();
        public List<LocationHistoryTotalDTO> Totals { get; set; } = new();
    }
}
