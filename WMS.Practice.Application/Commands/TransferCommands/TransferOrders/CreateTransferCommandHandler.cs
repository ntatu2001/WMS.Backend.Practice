namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class CreateTransferCommandHandler : IRequestHandler<CreateTransferCommand, string>
    {
        private readonly ITransferOrderRepository _transferOrderRepository;
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IMaterialRepository _materialRepository;
        private readonly IMaterialSubLotRepository _materialSubLotRepository;
        private readonly IStockTakeRepository _stockTakeRepository;

        public CreateTransferCommandHandler(ITransferOrderRepository transferOrderRepository, IWarehouseRepository warehouseRepository,
                                            IEmployeeRepository employeeRepository, IMaterialRepository materialRepository,
                                            IMaterialSubLotRepository materialSubLotRepository, IStockTakeRepository stockTakeRepository)
        {
            _transferOrderRepository = transferOrderRepository;
            _warehouseRepository = warehouseRepository;
            _employeeRepository = employeeRepository;
            _materialRepository = materialRepository;
            _materialSubLotRepository = materialSubLotRepository;
            _stockTakeRepository = stockTakeRepository;
        }

        public async Task<string> Handle(CreateTransferCommand request, CancellationToken cancellationToken)
        {
            if (request.FromWarehouseId == request.ToWarehouseId)
                throw new SameWarehouseTransferException(request.FromWarehouseId);

            if (await _warehouseRepository.ExistsAsync(request.FromWarehouseId) is false)
                throw new EntityNotFoundException(nameof(Warehouse), request.FromWarehouseId);

            if (await _warehouseRepository.ExistsAsync(request.ToWarehouseId) is false)
                throw new EntityNotFoundException(nameof(Warehouse), request.ToWarehouseId);

            if (await _employeeRepository.ExistAsync(request.RequestedByEmployeeId) is false)
                throw new EntityNotFoundException(nameof(Employee), request.RequestedByEmployeeId);

            if (request.Entries is null || request.Entries.Count == 0)
                throw new Exception("A Transfer must contain at least one entry.");

            var newTransferOrder = new TransferOrder(transferId: Guid.NewGuid().ToString(),
                                                     transferDate: request.TransferDate ?? DateTime.Now.ToVietNamTime(),
                                                     fromWarehouseId: request.FromWarehouseId,
                                                     toWarehouseId: request.ToWarehouseId,
                                                     requestedByEmployeeId: request.RequestedByEmployeeId,
                                                     note: request.Note ?? "");

            var entriesByMaterialId = new Dictionary<string, TransferEntry>();

            foreach (var entryCommand in request.Entries)
            {
                var materialSubLot = await _materialSubLotRepository.GetMaterialSubLotByIdAsync(entryCommand.MaterialSubLotId)
                                  ?? throw new EntityNotFoundException(nameof(MaterialSubLot), entryCommand.MaterialSubLotId);

                if (materialSubLot.Location.WarehouseId != request.FromWarehouseId)
                    throw new Exception($"MaterialSubLot {entryCommand.MaterialSubLotId} does not belong to warehouse {request.FromWarehouseId}.");

                if (materialSubLot.ExistingQuantity < entryCommand.Quantity)
                    throw new InsufficientQuantityException(entryCommand.MaterialSubLotId, entryCommand.Quantity, materialSubLot.ExistingQuantity);

                if (await _stockTakeRepository.ExistsPendingStockTakeByLotNumberAsync(materialSubLot.LotNumber))
                    throw new Exception($"Cannot transfer MaterialSubLot {entryCommand.MaterialSubLotId}: LotNumber {materialSubLot.LotNumber} " +
                        $"has a pending StockTake. Please complete or cancel it before creating this transfer.");

                var materialId = materialSubLot.MaterialLot.MaterialId;

                if (entriesByMaterialId.TryGetValue(materialId, out var transferEntry) is false)
                {
                    var material = await _materialRepository.GetMaterialByIdAsync(materialId)
                                ?? throw new EntityNotFoundException(nameof(Material), materialId);

                    transferEntry = new TransferEntry(transferEntryId: Guid.NewGuid().ToString(),
                                                      transferId: newTransferOrder.TransferId,
                                                      materialId: materialId,
                                                      materialName: material.MaterialName);

                    entriesByMaterialId.Add(materialId, transferEntry);
                    newTransferOrder.AddEntry(transferEntry);
                }

                var transferSubLot = new TransferSubLot(transferSubLotId: Guid.NewGuid().ToString(),
                                                        transferEntryId: transferEntry.TransferEntryId,
                                                        materialSubLotId: materialSubLot.MaterialSubLotId,
                                                        lotNumber: materialSubLot.LotNumber,
                                                        quantity: entryCommand.Quantity,
                                                        fromLocationId: materialSubLot.LocationId);

                transferEntry.AddSubLot(transferSubLot);
            }

            _transferOrderRepository.Create(newTransferOrder);

            await _transferOrderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return newTransferOrder.TransferId;
        }
    }
}
