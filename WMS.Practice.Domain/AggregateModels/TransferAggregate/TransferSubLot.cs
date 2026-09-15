namespace WMS.Practice.Domain.AggregateModels.TransferAggregate
{
    public class TransferSubLot : Entity, IAggregateModel
    {
        public string TransferSubLotId { get; private set; }
        public string TransferEntryId { get; private set; }
        public TransferEntry TransferEntry { get; private set; }
        public string MaterialSubLotId { get; private set; }
        public string LotNumber { get; private set; }
        public double Quantity { get; private set; }
        public string FromLocationId { get; private set; }
        public string? ToLocationId { get; private set; }
        public string? ToMaterialSubLotId { get; private set; }

        public TransferSubLot(string transferSubLotId, string transferEntryId, string materialSubLotId, string lotNumber,
                              double quantity, string fromLocationId)
        {
            TransferSubLotId = transferSubLotId;
            TransferEntryId = transferEntryId;
            MaterialSubLotId = materialSubLotId;
            LotNumber = lotNumber;
            Quantity = quantity;
            FromLocationId = fromLocationId;
        }

        public void MarkArrived(string toLocationId, string toMaterialSubLotId)
        {
            ToLocationId = toLocationId;
            ToMaterialSubLotId = toMaterialSubLotId;
        }
    }
}
