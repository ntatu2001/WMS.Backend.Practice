namespace WMS.Practice.Infrastructure.Repositories.MaterialRepositories
{
    public class LotCounterRepository : BaseRepository, ILotCounterRepository
    {
        public LotCounterRepository(WMSDbContext context) : base(context)
        {
        }

        /// <summary>
        /// Atomically reserves the next sequence number for the given (Prefix, CounterDate) pair
        /// using a single MERGE ... WITH (HOLDLOCK) statement, so concurrent requests for the same
        /// prefix/day never hand out the same sequence number. Keyed by prefix (not a specific
        /// WarehouseId) because multiple warehouses can share a prefix and must share one sequence.
        /// </summary>
        public async Task<int> GetNextSequenceAsync(string prefix, DateTime counterDate)
        {
            var date = counterDate.Date;

            var results = await _context.Database.SqlQueryRaw<int>(
                @"MERGE LotCounters WITH (HOLDLOCK) AS target
                  USING (SELECT {0} AS Prefix, {1} AS CounterDate) AS source
                  ON target.Prefix = source.Prefix AND target.CounterDate = source.CounterDate
                  WHEN MATCHED THEN
                      UPDATE SET LastSequence = LastSequence + 1
                  WHEN NOT MATCHED THEN
                      INSERT (Prefix, CounterDate, LastSequence) VALUES (source.Prefix, source.CounterDate, 1)
                  OUTPUT INSERTED.LastSequence;",
                prefix, date).ToListAsync();

            return results.Single();
        }
    }
}
