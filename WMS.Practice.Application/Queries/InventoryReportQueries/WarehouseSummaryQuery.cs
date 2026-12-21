namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record WarehouseSummaryQuery(string? WarehouseId) : IRequest<WarehouseSummaryDTO>;
}
