namespace WMS.Practice.Domain.AggregateModels.InventoryIssueAggregate
{
    public class IssueLot : Entity, IAggregateModel
    {
        public string IssueLotId { get; set; }
        public double RequestedQuantity { get; set; }
        public List<IssueSubLot> IssueSubLots { get; set; } = new List<IssueSubLot>();
        public Material Material { get; set; } = null!;
        public LotStatus LotStatus { get; set; }
        public string MaterialLotId { get; set; }
        public MaterialLot MaterialLot { get; set; } = null!;
        public string InventoryIssueEntryId { get; set; }
        public InventoryIssueEntry InventoryIssueEntry { get; set; } = null!;
        public IssueLot(string issueLotId, double requestedQuantity, LotStatus lotStatus, string materialLotId, string inventoryIssueEntryId)
        {
            if (string.IsNullOrWhiteSpace(issueLotId))
                throw new ArgumentNullException(nameof(issueLotId));

            if (requestedQuantity < 0)
                throw new ArgumentException("Requested quantity cannot be negative.", nameof(requestedQuantity));

            IssueLotId = issueLotId;
            RequestedQuantity = requestedQuantity;
            LotStatus = lotStatus;
            MaterialLotId = materialLotId;
            InventoryIssueEntryId = inventoryIssueEntryId;
        }

        public bool IsDone() => LotStatus is LotStatus.Done;
        public bool IsPending() => LotStatus is LotStatus.Pending;

        public void Update(double? requestedQuantity = null, LotStatus? lotStatus = null)
        {
            RequestedQuantity = requestedQuantity ?? RequestedQuantity;
            LotStatus = lotStatus ?? LotStatus;
        }

        public void AddSubLot(IssueSubLot issueSubLot)
        {
            IssueSubLots ??= new List<IssueSubLot>();
            IssueSubLots.Add(issueSubLot);
        }
    }
}
