namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class CancelTransferCommand : IRequest<TransferOrderDTO>
    {
        public string TransferId { get; set; }
        public string? Reason { get; set; }

        public CancelTransferCommand(string transferId, string? reason)
        {
            TransferId = transferId;
            Reason = reason;
        }
    }
}
