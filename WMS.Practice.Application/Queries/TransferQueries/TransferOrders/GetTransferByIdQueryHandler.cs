namespace WMS.Practice.Application.Queries.TransferQueries.TransferOrders
{
    public class GetTransferByIdQueryHandler : IRequestHandler<GetTransferByIdQuery, TransferOrderDTO>
    {
        private readonly ITransferOrderRepository _transferOrderRepository;
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IMapper _mapper;

        public GetTransferByIdQueryHandler(ITransferOrderRepository transferOrderRepository, IWarehouseRepository warehouseRepository,
                                           IEmployeeRepository employeeRepository, IMapper mapper)
        {
            _transferOrderRepository = transferOrderRepository;
            _warehouseRepository = warehouseRepository;
            _employeeRepository = employeeRepository;
            _mapper = mapper;
        }

        public async Task<TransferOrderDTO> Handle(GetTransferByIdQuery request, CancellationToken cancellationToken)
        {
            var transferOrder = await _transferOrderRepository.GetTransferByIdAsync(request.TransferId)
                             ?? throw new EntityNotFoundException(nameof(TransferOrder), request.TransferId);

            var fromWarehouseName = await _warehouseRepository.GetWarehouseNameByIdAsync(transferOrder.FromWarehouseId)
                                 ?? throw new EntityNotFoundException(nameof(Warehouse), transferOrder.FromWarehouseId);

            var toWarehouseName = await _warehouseRepository.GetWarehouseNameByIdAsync(transferOrder.ToWarehouseId)
                               ?? throw new EntityNotFoundException(nameof(Warehouse), transferOrder.ToWarehouseId);

            var requestedByEmployeeName = await _employeeRepository.GetEmployeeNameByIdAsync(transferOrder.RequestedByEmployeeId)
                                       ?? throw new EntityNotFoundException(nameof(Employee), transferOrder.RequestedByEmployeeId);

            var receivedByEmployeeName = transferOrder.ReceivedByEmployeeId is not null
                                        ? await _employeeRepository.GetEmployeeNameByIdAsync(transferOrder.ReceivedByEmployeeId)
                                        : null;

            var entries = _mapper.Map<List<TransferEntryDTO>>(transferOrder.Entries);

            return new TransferOrderDTO(transferId: transferOrder.TransferId,
                                        transferDate: transferOrder.TransferDate,
                                        fromWarehouseId: transferOrder.FromWarehouseId,
                                        fromWarehouseName: fromWarehouseName,
                                        toWarehouseId: transferOrder.ToWarehouseId,
                                        toWarehouseName: toWarehouseName,
                                        requestedByEmployeeId: transferOrder.RequestedByEmployeeId,
                                        requestedByEmployeeName: requestedByEmployeeName,
                                        receivedByEmployeeId: transferOrder.ReceivedByEmployeeId,
                                        receivedByEmployeeName: receivedByEmployeeName,
                                        status: transferOrder.Status,
                                        note: transferOrder.Note,
                                        departedAt: transferOrder.DepartedAt,
                                        completedAt: transferOrder.CompletedAt,
                                        entries: entries);
        }
    }
}
