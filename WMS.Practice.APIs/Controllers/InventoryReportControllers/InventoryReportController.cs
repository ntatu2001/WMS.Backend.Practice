namespace WMS.Practice.APIs.Controllers.InventoryReportControllers
{
    /// <summary>
    /// Read-only aggregation reports (spec: UserGuide/Backend_Aggregation_Endpoints.md).
    /// Errors map to 400 (invalid parameter), 404 (unknown id) and 408 (statement timeout).
    /// </summary>
    [ApiController]
    [Route("WarehouseAPI/[controller]")]
    [Authorize(Roles = "Manager,Admin")]
    public class InventoryReportController : ApiControllerBase
    {
        public InventoryReportController(IMediator mediator) : base(mediator)
        {
        }

        [HttpGet("SearchOrders")]
        public Task<IActionResult> SearchOrders(
            string? kind, string? orderId, string? purchaseOrder, string? lotNumber, string? partner, string? material,
            string? warehouse, [FromQuery] string[] status, DateOnly? from, DateOnly? to, int? limit)
            => ReportAsync(new SearchOrdersQuery(
                new OrderFilter(kind, orderId, purchaseOrder, lotNumber, partner, material, warehouse, status, from, to), limit));

        [HttpGet("OrderStatistics")]
        public Task<IActionResult> OrderStatistics(
            string? kind, string? groupBy, string? orderId, string? purchaseOrder, string? lotNumber, string? partner,
            string? material, string? warehouse, [FromQuery] string[] status, DateOnly? from, DateOnly? to)
            => ReportAsync(new OrderStatisticsQuery(
                new OrderFilter(kind, orderId, purchaseOrder, lotNumber, partner, material, warehouse, status, from, to), groupBy));

        [HttpGet("WarehouseSummary")]
        public Task<IActionResult> WarehouseSummary(string? warehouseId)
            => ReportAsync(new WarehouseSummaryQuery(warehouseId));

        [HttpGet("SearchLocations")]
        public Task<IActionResult> SearchLocations(
            string? warehouseId, string? locationPrefix, string? status, double? minRate, double? maxRate,
            int? minLots, string? problem, int? limit)
            => ReportAsync(new SearchLocationsQuery(
                new SearchLocationsFilter(warehouseId, locationPrefix, status, minRate, maxRate, minLots, problem, limit)));

        [HttpGet("StockSummary")]
        public Task<IActionResult> StockSummary(
            string? groupBy, string? warehouseId, string? materialId, string? materialClass, string? locationPrefix, string? stockLevel)
            => ReportAsync(new StockSummaryQuery(
                new StockSummaryFilter(groupBy, warehouseId, materialId, materialClass, locationPrefix, stockLevel)));

        [HttpGet("FindLots")]
        public Task<IActionResult> FindLots(
            string? materialId, string? warehouseId, [FromQuery] string[] status, double? maxQuantity,
            DateOnly? receivedBefore, bool? neverIssued, string? sort, int? limit)
            => ReportAsync(new FindLotsQuery(
                new FindLotsFilter(materialId, warehouseId, status, maxQuantity, receivedBefore, neverIssued, sort, limit)));

        [HttpGet("MovementReport")]
        public Task<IActionResult> MovementReport(DateOnly? from, DateOnly? to, string? warehouseId, string? materialId, string? groupBy)
            => ReportAsync(new MovementReportQuery(new MovementReportFilter(from, to, warehouseId, materialId, groupBy)));

        [HttpGet("SearchStockTakes")]
        public Task<IActionResult> SearchStockTakes(
            string? warehouseId, string? lotNumber, [FromQuery] string[] status, string? type, string? reason,
            DateOnly? from, DateOnly? to, int? limit)
            => ReportAsync(new SearchStockTakesQuery(
                new StockTakeFilter(warehouseId, lotNumber, status, type, reason, from, to, limit)));

        [HttpGet("LocationHistory")]
        public Task<IActionResult> LocationHistory(string? locationId, DateOnly? from, DateOnly? to, int? limit)
            => ReportAsync(new LocationHistoryQuery(locationId, from, to, limit));

        // The base RequestAsync turns every exception into 400, so this controller maps its own errors.
        private async Task<IActionResult> ReportAsync<T>(IRequest<T> request)
        {
            try
            {
                return Ok(await _mediator.Send(request, HttpContext.RequestAborted));
            }
            catch (InvalidParameterException ex)
            {
                return BadRequest(new ErrorResponse(ex));
            }
            catch (EntityNotFoundException ex)
            {
                return NotFound(new ErrorResponse("NotFound", ex.Message, ""));
            }
            catch (ReportTimeoutException ex)
            {
                return StatusCode(StatusCodes.Status408RequestTimeout, new ErrorResponse(ex));
            }
        }
    }
}
