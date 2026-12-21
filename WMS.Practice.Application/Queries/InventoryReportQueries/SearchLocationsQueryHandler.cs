namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class SearchLocationsQueryHandler : IRequestHandler<SearchLocationsQuery, ReportPageDTO<LocationRowDTO>>
    {
        private readonly IInventoryReportService _reports;

        public SearchLocationsQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<ReportPageDTO<LocationRowDTO>> Handle(SearchLocationsQuery request, CancellationToken ct) => _reports.SearchLocationsAsync(request.Filter, ct);
    }
}
