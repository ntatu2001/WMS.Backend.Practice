namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record SearchLocationsQuery(SearchLocationsFilter Filter) : IRequest<ReportPageDTO<LocationRowDTO>>;
}
