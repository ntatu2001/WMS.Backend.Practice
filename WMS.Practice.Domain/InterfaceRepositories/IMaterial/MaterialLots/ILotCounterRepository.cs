namespace WMS.Practice.Domain.InterfaceRepositories.IMaterial
{
    public interface ILotCounterRepository : IRepository<LotCounter>
    {
        /// <summary>
        /// Atomically increments (or creates) the counter for the given lot-code prefix and date, and
        /// returns the newly reserved sequence number. Safe under concurrent callers. Keyed by prefix
        /// (not a specific WarehouseId) so warehouses sharing a prefix draw from one shared sequence.
        /// </summary>
        Task<int> GetNextSequenceAsync(string prefix, DateTime counterDate);
    }
}
