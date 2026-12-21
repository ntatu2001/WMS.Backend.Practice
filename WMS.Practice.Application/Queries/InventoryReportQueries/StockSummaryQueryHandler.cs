namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class StockSummaryQueryHandler : IRequestHandler<StockSummaryQuery, ReportPageDTO<StockRowDTO>>
    {
        private readonly IInventoryReportService _reports;

        public StockSummaryQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<ReportPageDTO<StockRowDTO>> Handle(StockSummaryQuery request, CancellationToken ct) => _reports.StockSummaryAsync(request.Filter, ct);
    }
}
