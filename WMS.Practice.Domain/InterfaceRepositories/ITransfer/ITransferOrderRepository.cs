namespace WMS.Practice.Domain.InterfaceRepositories.ITransfer
{
    public interface ITransferOrderRepository : IRepository<TransferOrder>
    {
        Task<bool> ExistsAsync(string transferId);
        Task<TransferOrder?> GetTransferByIdAsync(string transferId);
        IQueryable<TransferOrder> QueryTransfers();
        void Create(TransferOrder transferOrder);
        void Update(TransferOrder transferOrder);
    }
}
