namespace WMS.Practice.Domain.AggregateModels.MaterialAggregate
{
    /// <summary>
    /// Tracks the last sequence number issued for a given (Prefix, Date) pair so that
    /// <see cref="MaterialLot.LotNumber"/> values can be generated atomically without race conditions.
    /// Keyed by the lot-code Prefix (the letters in front of the date, e.g. "NVL"), not by a specific
    /// Warehouse, because several warehouses (e.g. NVL01/NVL02) can share the same Prefix and must
    /// draw from a single shared sequence per day to avoid generating duplicate lot codes.
    /// </summary>
    public class LotCounter : Entity, IAggregateModel
    {
        public string Prefix { get; private set; }
        public DateTime CounterDate { get; private set; }
        public int LastSequence { get; private set; }

        public LotCounter(string prefix, DateTime counterDate, int lastSequence)
        {
            Prefix = prefix;
            CounterDate = counterDate.Date;
            LastSequence = lastSequence;
        }
    }
}
