namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record MovementReportQuery(MovementReportFilter Filter) : IRequest<MovementReportDTO>;
}
