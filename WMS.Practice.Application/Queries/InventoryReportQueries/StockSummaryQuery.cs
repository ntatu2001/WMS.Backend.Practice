namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record StockSummaryQuery(StockSummaryFilter Filter) : IRequest<ReportPageDTO<StockRowDTO>>;
}
