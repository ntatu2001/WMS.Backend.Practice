namespace WMS.Practice.Application.Queries.InventoryReportQueries
{
    public record FindLotsQuery(FindLotsFilter Filter) : IRequest<ReportPageDTO<LotRowDTO>>;
}
