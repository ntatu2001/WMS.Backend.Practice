namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class OrderStatisticsQueryHandler : IRequestHandler<OrderStatisticsQuery, OrderStatisticsDTO>
    {
        private readonly IInventoryReportService _reports;

        public OrderStatisticsQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<OrderStatisticsDTO> Handle(OrderStatisticsQuery request, CancellationToken ct) => _reports.OrderStatisticsAsync(request.Filter, request.GroupBy, ct);
    }
}
