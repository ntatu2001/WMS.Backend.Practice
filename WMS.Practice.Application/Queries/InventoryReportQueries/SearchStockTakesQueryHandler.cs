namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class SearchStockTakesQueryHandler : IRequestHandler<SearchStockTakesQuery, StockTakeReportDTO>
    {
        private readonly IInventoryReportService _reports;

        public SearchStockTakesQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<StockTakeReportDTO> Handle(SearchStockTakesQuery request, CancellationToken ct) => _reports.SearchStockTakesAsync(request.Filter, ct);
    }
}
