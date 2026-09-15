namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class ConfirmTransferArrivalCommand : IRequest<TransferOrderDTO>
    {
        public string TransferId { get; set; }
        public string ReceivedByEmployeeId { get; set; }
        public List<SubLotPlacementCommand> SubLotPlacements { get; set; }

        public ConfirmTransferArrivalCommand(string transferId, string receivedByEmployeeId, List<SubLotPlacementCommand> subLotPlacements)
        {
            TransferId = transferId;
            ReceivedByEmployeeId = receivedByEmployeeId;
            SubLotPlacements = subLotPlacements;
        }
    }

    public class SubLotPlacementCommand
    {
        public string TransferSubLotId { get; set; }
        public string ToLocationId { get; set; }

        public SubLotPlacementCommand(string transferSubLotId, string toLocationId)
        {
            TransferSubLotId = transferSubLotId;
            ToLocationId = toLocationId;
        }
    }
}
