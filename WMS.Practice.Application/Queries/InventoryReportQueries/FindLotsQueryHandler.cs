namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class FindLotsQueryHandler : IRequestHandler<FindLotsQuery, ReportPageDTO<LotRowDTO>>
    {
        private readonly IInventoryReportService _reports;

        public FindLotsQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<ReportPageDTO<LotRowDTO>> Handle(FindLotsQuery request, CancellationToken ct) => _reports.FindLotsAsync(request.Filter, ct);
    }
}
