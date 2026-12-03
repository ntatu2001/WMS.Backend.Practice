namespace WMS.Practice.Infrastructure.Repositories.MaterialRepositories
{
    public class LotCounterRepository : BaseRepository, ILotCounterRepository
    {
        public LotCounterRepository(WMSDbContext context) : base(context)
        {
        }

        /// <summary>
        /// Atomically reserves the next sequence number for the given (Prefix, CounterDate) pair
        /// using a single INSERT ... ON CONFLICT DO UPDATE statement, so concurrent requests for the same
        /// prefix/day never hand out the same sequence number. Keyed by prefix (not a specific
        /// WarehouseId) because multiple warehouses can share a prefix and must share one sequence.
        /// </summary>
        public async Task<int> GetNextSequenceAsync(string prefix, DateTime counterDate)
        {
            var date = counterDate.Date;

            var results = await _context.Database.SqlQueryRaw<int>(
                @"INSERT INTO ""LotCounters"" (""Prefix"", ""CounterDate"", ""LastSequence"")
                  VALUES ({0}, {1}, 1)
                  ON CONFLICT (""Prefix"", ""CounterDate"")
                  DO UPDATE SET ""LastSequence"" = ""LotCounters"".""LastSequence"" + 1
                  RETURNING ""LastSequence"" AS ""Value""",
                prefix, DateOnly.FromDateTime(date)).ToListAsync();

            return results.Single();
        }
    }
}
