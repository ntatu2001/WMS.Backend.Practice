namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class WarehouseSummaryQueryHandler : IRequestHandler<WarehouseSummaryQuery, WarehouseSummaryDTO>
    {
        private readonly IInventoryReportService _reports;

        public WarehouseSummaryQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<WarehouseSummaryDTO> Handle(WarehouseSummaryQuery request, CancellationToken ct) => _reports.WarehouseSummaryAsync(request.WarehouseId, ct);
    }
}
