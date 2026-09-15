namespace WMS.Practice.Domain.AggregateModels.TransferAggregate
{
    public class TransferEntry : Entity, IAggregateModel
    {
        public string TransferEntryId { get; private set; }
        public string TransferId { get; private set; }
        public TransferOrder TransferOrder { get; private set; }
        public string MaterialId { get; private set; }
        public string MaterialName { get; private set; }
        public double TotalQuantity { get; private set; }
        public List<TransferSubLot> SubLots { get; private set; }

        public TransferEntry(string transferEntryId, string transferId, string materialId, string materialName)
        {
            TransferEntryId = transferEntryId;
            TransferId = transferId;
            MaterialId = materialId;
            MaterialName = materialName;
            TotalQuantity = 0;
            SubLots = new List<TransferSubLot>();
        }

        public void AddSubLot(TransferSubLot subLot)
        {
            SubLots ??= new List<TransferSubLot>();
            SubLots.Add(subLot);
            TotalQuantity += subLot.Quantity;
        }
    }
}
