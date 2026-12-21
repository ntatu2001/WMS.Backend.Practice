namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record SearchStockTakesQuery(StockTakeFilter Filter) : IRequest<StockTakeReportDTO>;
}
