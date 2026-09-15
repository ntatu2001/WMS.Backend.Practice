namespace WMS.Practice.APIs.Controllers.TransferControllers
{
    [ApiController]
    [Route("WarehouseAPI/[controller]")]
    [Authorize(Roles = "Manager,Admin")]
    public class TransferController : ApiControllerBase
    {
        public TransferController(IMediator mediator) : base(mediator)
        {
        }

        [HttpPost("CreateTransfer")]
        public async Task<IActionResult> CreateTransfer([FromBody] CreateTransferCommand command)
        {
            return await RequestAsync(command);
        }

        [HttpGet("GetAllTransfers")]
        public async Task<IActionResult> GetAllTransfers(TransferStatus? status = null, string? fromWarehouseId = null, string? toWarehouseId = null,
                                                          DateTime? fromDate = null, DateTime? toDate = null, int? pageNumber = null, int? itemsPerPage = null)
        {
            var query = new GetAllTransfersQuery(status: status, fromWarehouseId: fromWarehouseId, toWarehouseId: toWarehouseId,
                                                 fromDate: fromDate, toDate: toDate, pageNumber: pageNumber, itemsPerPage: itemsPerPage);

            return await RequestAsync(query);
        }

        [HttpGet("GetTransferById/{transferId}")]
        public async Task<IActionResult> GetTransferById(string transferId)
        {
            var query = new GetTransferByIdQuery(transferId);

            return await RequestAsync(query);
        }

        [HttpPut("ConfirmDeparture/{transferId}")]
        public async Task<IActionResult> ConfirmDeparture(string transferId)
        {
            var command = new ConfirmTransferDepartureCommand(transferId);

            return await RequestAsync(command);
        }

        [HttpPut("ConfirmArrival")]
        public async Task<IActionResult> ConfirmArrival([FromBody] ConfirmTransferArrivalCommand command)
        {
            return await RequestAsync(command);
        }

        [HttpPut("CancelTransfer/{transferId}")]
        public async Task<IActionResult> CancelTransfer(string transferId, [FromBody] CancelTransferRequestBody? body)
        {
            var command = new CancelTransferCommand(transferId, body?.Reason);

            return await RequestAsync(command);
        }
    }

    public class CancelTransferRequestBody
    {
        public string? Reason { get; set; }
    }
}
