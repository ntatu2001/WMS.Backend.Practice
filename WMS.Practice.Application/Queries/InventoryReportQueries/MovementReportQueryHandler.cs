namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public class MovementReportQueryHandler : IRequestHandler<MovementReportQuery, MovementReportDTO>
    {
        private readonly IInventoryReportService _reports;

        public MovementReportQueryHandler(IInventoryReportService reports)
        {
            _reports = reports;
        }

        public Task<MovementReportDTO> Handle(MovementReportQuery request, CancellationToken ct) => _reports.MovementReportAsync(request.Filter, ct);
    }
}
