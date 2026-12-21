namespace WMS.Practice.Application.Services.InventoryReports
{
    /// <summary>Read-only aggregation reports over warehouse data. See UserGuide/Backend_Aggregation_Endpoints.md.</summary>
    public interface IInventoryReportService
    {
        Task<ReportPageDTO<OrderRowDTO>> SearchOrdersAsync(OrderFilter filter, int? limit, CancellationToken ct);
        Task<OrderStatisticsDTO> OrderStatisticsAsync(OrderFilter filter, string? groupBy, CancellationToken ct);
        Task<WarehouseSummaryDTO> WarehouseSummaryAsync(string? warehouseId, CancellationToken ct);
        Task<ReportPageDTO<LocationRowDTO>> SearchLocationsAsync(SearchLocationsFilter filter, CancellationToken ct);
        Task<ReportPageDTO<StockRowDTO>> StockSummaryAsync(StockSummaryFilter filter, CancellationToken ct);
        Task<ReportPageDTO<LotRowDTO>> FindLotsAsync(FindLotsFilter filter, CancellationToken ct);
        Task<MovementReportDTO> MovementReportAsync(MovementReportFilter filter, CancellationToken ct);
        Task<StockTakeReportDTO> SearchStockTakesAsync(StockTakeFilter filter, CancellationToken ct);
        Task<LocationHistoryDTO> LocationHistoryAsync(string? locationId, DateOnly? from, DateOnly? to, int? limit, CancellationToken ct);
    }

    public record OrderFilter(
        string? Kind, string? OrderId = null, string? PurchaseOrder = null, string? LotNumber = null,
        string? Partner = null, string? Material = null, string? Warehouse = null,
        IReadOnlyList<string>? Status = null, DateOnly? From = null, DateOnly? To = null);

    public record SearchLocationsFilter(
        string? WarehouseId = null, string? LocationPrefix = null, string? Status = null,
        double? MinRate = null, double? MaxRate = null, int? MinLots = null, string? Problem = null, int? Limit = null);

    public record StockSummaryFilter(
        string? GroupBy = null, string? WarehouseId = null, string? MaterialId = null,
        string? MaterialClass = null, string? LocationPrefix = null, string? StockLevel = null);

    public record FindLotsFilter(
        string? MaterialId = null, string? WarehouseId = null, IReadOnlyList<string>? Status = null,
        double? MaxQuantity = null, DateOnly? ReceivedBefore = null, bool? NeverIssued = null,
        string? Sort = null, int? Limit = null);

    public record MovementReportFilter(
        DateOnly? From, DateOnly? To, string? WarehouseId = null, string? MaterialId = null, string? GroupBy = null);

    public record StockTakeFilter(
        string? WarehouseId = null, string? LotNumber = null, IReadOnlyList<string>? Status = null,
        string? Type = null, string? Reason = null, DateOnly? From = null, DateOnly? To = null, int? Limit = null);
}
