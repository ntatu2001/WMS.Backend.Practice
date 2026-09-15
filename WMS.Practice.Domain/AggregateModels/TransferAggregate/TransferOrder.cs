namespace WMS.Practice.Domain.AggregateModels.TransferAggregate
{
    public class TransferOrder : Entity, IAggregateModel
    {
        public string TransferId { get; private set; }
        public DateTime TransferDate { get; private set; }
        public string FromWarehouseId { get; private set; }
        public Warehouse FromWarehouse { get; private set; }
        public string ToWarehouseId { get; private set; }
        public Warehouse ToWarehouse { get; private set; }
        public string RequestedByEmployeeId { get; private set; }
        public Employee RequestedByEmployee { get; private set; }
        public string? ReceivedByEmployeeId { get; private set; }
        public Employee? ReceivedByEmployee { get; private set; }
        public TransferStatus Status { get; private set; }
        public string Note { get; private set; }
        public DateTime? DepartedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }
        public List<TransferEntry> Entries { get; private set; }

        public TransferOrder(string transferId, DateTime transferDate, string fromWarehouseId, string toWarehouseId,
                             string requestedByEmployeeId, string note)
        {
            TransferId = transferId;
            TransferDate = transferDate;
            FromWarehouseId = fromWarehouseId;
            ToWarehouseId = toWarehouseId;
            RequestedByEmployeeId = requestedByEmployeeId;
            Note = note;
            Status = TransferStatus.Pending;
            Entries = new List<TransferEntry>();
        }

        public bool IsPending() => Status is TransferStatus.Pending;
        public bool IsInTransit() => Status is TransferStatus.InTransit;
        public bool IsDone() => Status is TransferStatus.Done;
        public bool IsCancelled() => Status is TransferStatus.Cancelled;

        public void AddEntry(TransferEntry entry)
        {
            Entries ??= new List<TransferEntry>();
            Entries.Add(entry);
        }

        public TransferEntry? FindEntry(string transferEntryId)
        {
            return Entries?.FirstOrDefault(x => x.TransferEntryId.Equals(transferEntryId, StringComparison.OrdinalIgnoreCase));
        }

        public IEnumerable<TransferSubLot> GetAllSubLots() => Entries.SelectMany(e => e.SubLots);

        public void MarkDeparted()
        {
            Status = TransferStatus.InTransit;
            DepartedAt = DateTime.Now.ToVietNamTime();
        }

        public void MarkArrived(string receivedByEmployeeId)
        {
            Status = TransferStatus.Done;
            ReceivedByEmployeeId = receivedByEmployeeId;
            CompletedAt = DateTime.Now.ToVietNamTime();
        }

        public void MarkCancelled(string? reason = null)
        {
            Status = TransferStatus.Cancelled;

            if (string.IsNullOrWhiteSpace(reason) is false)
                Note = string.IsNullOrWhiteSpace(Note) ? reason : $"{Note} | Cancelled: {reason}";
        }

        public void RaiseInventoryLog(MaterialLot materialLot, double signedChangedQuantity, string warehouseId)
        {
            var previousQuantity = materialLot.GetExistingQuantity();

            AddDomainEvent(new InventoryLogAddedDomainEvent(transactionType: TransactionType.Transfer,
                                                            transactionDate: DateTime.Now.ToVietNamTime(),
                                                            previousQuantity: previousQuantity,
                                                            changedQuantity: signedChangedQuantity,
                                                            afterQuantity: previousQuantity + signedChangedQuantity,
                                                            note: $"Transfer {TransferId}",
                                                            lotNumber: materialLot.LotNumber,
                                                            warehouseId: warehouseId));
        }
    }
}
