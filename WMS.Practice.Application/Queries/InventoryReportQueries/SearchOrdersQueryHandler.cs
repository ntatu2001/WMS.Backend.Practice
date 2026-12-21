namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class SearchOrdersQueryHandler : IRequestHandler<SearchOrdersQuery, ReportPageDTO<OrderRowDTO>>
    {
        private readonly IInventoryReportService _reports;

        public SearchOrdersQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<ReportPageDTO<OrderRowDTO>> Handle(SearchOrdersQuery request, CancellationToken ct) => _reports.SearchOrdersAsync(request.Filter, request.Limit, ct);
    }
}
