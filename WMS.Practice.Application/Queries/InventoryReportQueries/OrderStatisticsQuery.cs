namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record OrderStatisticsQuery(OrderFilter Filter, string? GroupBy) : IRequest<OrderStatisticsDTO>;
}
