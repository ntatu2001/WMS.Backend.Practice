namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record LocationHistoryQuery(string? LocationId, DateOnly? From, DateOnly? To, int? Limit) : IRequest<LocationHistoryDTO>;
}
