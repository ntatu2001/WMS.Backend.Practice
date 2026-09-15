namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class CreateTransferCommand : IRequest<string>
    {
        public DateTime? TransferDate { get; set; }
        public string FromWarehouseId { get; set; }
        public string ToWarehouseId { get; set; }
        public string RequestedByEmployeeId { get; set; }
        public string? Note { get; set; }
        public List<CreateTransferEntryCommand> Entries { get; set; }

        public CreateTransferCommand(DateTime? transferDate, string fromWarehouseId, string toWarehouseId,
                                     string requestedByEmployeeId, string? note, List<CreateTransferEntryCommand> entries)
        {
            TransferDate = transferDate;
            FromWarehouseId = fromWarehouseId;
            ToWarehouseId = toWarehouseId;
            RequestedByEmployeeId = requestedByEmployeeId;
            Note = note;
            Entries = entries;
        }
    }

    public class CreateTransferEntryCommand
    {
        public string MaterialId { get; set; }
        public string MaterialSubLotId { get; set; }
        public string LotNumber { get; set; }
        public double Quantity { get; set; }

        public CreateTransferEntryCommand(string materialId, string materialSubLotId, string lotNumber, double quantity)
        {
            MaterialId = materialId;
            MaterialSubLotId = materialSubLotId;
            LotNumber = lotNumber;
            Quantity = quantity;
        }
    }
}
