namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class LocationHistoryQueryHandler : IRequestHandler<LocationHistoryQuery, LocationHistoryDTO>
    {
        private readonly IInventoryReportService _reports;

        public LocationHistoryQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<LocationHistoryDTO> Handle(LocationHistoryQuery request, CancellationToken ct) => _reports.LocationHistoryAsync(request.LocationId, request.From, request.To, request.Limit, ct);
    }
}
