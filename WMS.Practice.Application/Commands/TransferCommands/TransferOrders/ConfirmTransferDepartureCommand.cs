namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class ConfirmTransferDepartureCommand : IRequest<TransferOrderDTO>
    {
        public string TransferId { get; set; }

        public ConfirmTransferDepartureCommand(string transferId)
        {
            TransferId = transferId;
        }
    }
}
