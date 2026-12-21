namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record SearchOrdersQuery(OrderFilter Filter, int? Limit) : IRequest<ReportPageDTO<OrderRowDTO>>;
}
