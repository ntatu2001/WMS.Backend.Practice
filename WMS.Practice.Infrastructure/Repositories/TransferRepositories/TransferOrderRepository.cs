namespace WMS.Practice.Infrastructure.Repositories.TransferRepositories
{
    public class TransferOrderRepository : BaseRepository, ITransferOrderRepository
    {
        public TransferOrderRepository(WMSDbContext context) : base(context)
        {
        }

        public void Create(TransferOrder transferOrder)
        {
            _context.TransferOrders.Add(transferOrder);
        }

        public void Update(TransferOrder transferOrder)
        {
            _context.TransferOrders.Update(transferOrder);
        }

        public async Task<bool> ExistsAsync(string transferId)
        {
            return await _context.TransferOrders.AnyAsync(x => x.TransferId == transferId);
        }

        public async Task<TransferOrder?> GetTransferByIdAsync(string transferId)
        {
            return await _context.TransferOrders
                                 .Include(x => x.Entries)
                                    .ThenInclude(x => x.SubLots)
                                 .FirstOrDefaultAsync(x => x.TransferId == transferId);
        }

        public IQueryable<TransferOrder> QueryTransfers()
        {
            return _context.TransferOrders
                           .Include(x => x.Entries)
                              .ThenInclude(x => x.SubLots);
        }
    }
}
