namespace WMS.Practice.Application.Queries.TransferQueries.TransferOrders
{
    public class GetAllTransfersQueryHandler : IRequestHandler<GetAllTransfersQuery, QueryResult<TransferOrderSummaryDTO>>
    {
        private readonly ITransferOrderRepository _transferOrderRepository;
        private readonly IWarehouseRepository _warehouseRepository;

        public GetAllTransfersQueryHandler(ITransferOrderRepository transferOrderRepository, IWarehouseRepository warehouseRepository)
        {
            _transferOrderRepository = transferOrderRepository;
            _warehouseRepository = warehouseRepository;
        }

        public async Task<QueryResult<TransferOrderSummaryDTO>> Handle(GetAllTransfersQuery request, CancellationToken cancellationToken)
        {
            var query = _transferOrderRepository.QueryTransfers();

            if (request.Status.HasValue)
                query = query.Where(x => x.Status == request.Status.Value);

            if (!string.IsNullOrWhiteSpace(request.FromWarehouseId))
                query = query.Where(x => x.FromWarehouseId == request.FromWarehouseId);

            if (!string.IsNullOrWhiteSpace(request.ToWarehouseId))
                query = query.Where(x => x.ToWarehouseId == request.ToWarehouseId);

            if (request.FromDate.HasValue)
                query = query.Where(x => x.TransferDate.Date >= request.FromDate.Value.Date);

            if (request.ToDate.HasValue)
                query = query.Where(x => x.TransferDate.Date <= request.ToDate.Value.Date);

            query = query.OrderByDescending(x => x.TransferDate);

            var totalItems = await query.CountAsync(cancellationToken);

            if (request.PageNumber.HasValue && request.ItemsPerPage.HasValue)
            {
                var skip = (request.PageNumber.Value - 1) * request.ItemsPerPage.Value;
                query = query.Skip(skip).Take(request.ItemsPerPage.Value);
            }

            var transferOrders = await query.ToListAsync(cancellationToken);

            var warehouseNamesById = (await _warehouseRepository.GetAllWarehouseNameIdAsync())
                                     .ToDictionary(x => x.WarehouseId, x => x.WarehouseName);

            var summaries = transferOrders.Select(x => new TransferOrderSummaryDTO(
                transferId: x.TransferId,
                transferDate: x.TransferDate,
                fromWarehouseId: x.FromWarehouseId,
                fromWarehouseName: warehouseNamesById.GetValueOrDefault(x.FromWarehouseId, x.FromWarehouseId),
                toWarehouseId: x.ToWarehouseId,
                toWarehouseName: warehouseNamesById.GetValueOrDefault(x.ToWarehouseId, x.ToWarehouseId),
                requestedByEmployeeId: x.RequestedByEmployeeId,
                receivedByEmployeeId: x.ReceivedByEmployeeId,
                status: x.Status,
                note: x.Note)).ToList();

            return new QueryResult<TransferOrderSummaryDTO>(results: summaries, totalItems: totalItems);
        }
    }
}
