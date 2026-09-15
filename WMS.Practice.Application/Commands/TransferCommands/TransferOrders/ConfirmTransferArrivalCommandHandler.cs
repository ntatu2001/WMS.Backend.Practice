namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class ConfirmTransferArrivalCommandHandler : IRequestHandler<ConfirmTransferArrivalCommand, TransferOrderDTO>
    {
        private readonly ITransferOrderRepository _transferOrderRepository;
        private readonly ILocationRepository _locationRepository;
        private readonly IMaterialSubLotRepository _materialSubLotRepository;
        private readonly IMaterialLotRepository _materialLotRepository;
        private readonly IMaterialRepository _materialRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IStockLocationHistoryRepository _stockLocationHistoryRepository;
        private readonly ILocationCapacityService _locationCapacityService;
        private readonly IMediator _mediator;

        public ConfirmTransferArrivalCommandHandler(ITransferOrderRepository transferOrderRepository, ILocationRepository locationRepository,
                                                     IMaterialSubLotRepository materialSubLotRepository, IMaterialLotRepository materialLotRepository,
                                                     IMaterialRepository materialRepository, IEmployeeRepository employeeRepository,
                                                     IStockLocationHistoryRepository stockLocationHistoryRepository, ILocationCapacityService locationCapacityService,
                                                     IMediator mediator)
        {
            _transferOrderRepository = transferOrderRepository;
            _locationRepository = locationRepository;
            _materialSubLotRepository = materialSubLotRepository;
            _materialLotRepository = materialLotRepository;
            _materialRepository = materialRepository;
            _employeeRepository = employeeRepository;
            _stockLocationHistoryRepository = stockLocationHistoryRepository;
            _locationCapacityService = locationCapacityService;
            _mediator = mediator;
        }

        public async Task<TransferOrderDTO> Handle(ConfirmTransferArrivalCommand request, CancellationToken cancellationToken)
        {
            var transferOrder = await _transferOrderRepository.GetTransferByIdAsync(request.TransferId)
                             ?? throw new EntityNotFoundException(nameof(TransferOrder), request.TransferId);

            if (transferOrder.IsInTransit() is false)
                throw new InvalidTransferStatusException(transferOrder.TransferId, transferOrder.Status.ToString(), TransferStatus.InTransit.ToString());

            if (await _employeeRepository.ExistAsync(request.ReceivedByEmployeeId) is false)
                throw new EntityNotFoundException(nameof(Employee), request.ReceivedByEmployeeId);

            var allSubLots = transferOrder.GetAllSubLots().ToList();
            var placementBySubLotId = request.SubLotPlacements.ToDictionary(x => x.TransferSubLotId, x => x.ToLocationId);

            var missingSubLotIds = allSubLots.Where(x => placementBySubLotId.ContainsKey(x.TransferSubLotId) is false)
                                             .Select(x => x.TransferSubLotId)
                                             .ToList();

            if (missingSubLotIds.Count > 0)
                throw new IncompleteArrivalPlacementException(missingSubLotIds);

            var eventDate = DateTime.UtcNow;

            foreach (var subLot in allSubLots)
            {
                var toLocationId = placementBySubLotId[subLot.TransferSubLotId];

                var destinationLocation = await _locationRepository.GetLocationByIdAsync(toLocationId)
                                       ?? throw new EntityNotFoundException(nameof(Location), toLocationId);

                if (destinationLocation.WarehouseId != transferOrder.ToWarehouseId)
                    throw new Exception($"Location {toLocationId} does not belong to warehouse {transferOrder.ToWarehouseId}.");

                var sourceMaterialSubLot = await _materialSubLotRepository.GetMaterialSubLotByIdAsync(subLot.MaterialSubLotId)
                                       ?? throw new EntityNotFoundException(nameof(MaterialSubLot), subLot.MaterialSubLotId);

                var materialLot = sourceMaterialSubLot.MaterialLot;

                var material = await _materialRepository.GetMaterialByIdAsync(materialLot.MaterialId)
                            ?? throw new EntityNotFoundException(nameof(Material), materialLot.MaterialId);

                var (usedVolume, maxVolume) = await _locationCapacityService.CalculateLocationVolumeAsync(destinationLocation);

                if (material.TryCalculateUsedVolume(subLot.Quantity, out double incomingVolume) is false)
                    throw new Exception($"Cannot calculate used volume for MaterialSubLot {subLot.MaterialSubLotId}: " +
                        $"Material is missing PacketSize/VolumePacket properties");

                var resultingUsedVolume = usedVolume + incomingVolume;
                var resultingRate = maxVolume > 0 ? (resultingUsedVolume / maxVolume) * 100 : 100.0;

                if (resultingRate >= 100.0)
                    throw new LocationCapacityExceededException(locationId: toLocationId,
                                                                 maxVolume: maxVolume,
                                                                 currentUsedVolume: usedVolume,
                                                                 incomingVolume: incomingVolume,
                                                                 resultingRate: resultingRate);

                var newMaterialSubLot = new MaterialSubLot(materialSubLotId: Guid.NewGuid().ToString(),
                                                           subLotStatus: LotStatus.Done,
                                                           existingQuantity: subLot.Quantity,
                                                           unitOfMeasure: sourceMaterialSubLot.UnitOfMeasure,
                                                           locationId: toLocationId,
                                                           lotNumber: subLot.LotNumber);

                materialLot.AddSubLot(newMaterialSubLot);
                _materialLotRepository.Update(materialLot);

                _stockLocationHistoryRepository.Create(new StockLocationHistory(stockLocationHistoryId: Guid.NewGuid().ToString(),
                                                                                materialSubLotId: newMaterialSubLot.MaterialSubLotId,
                                                                                lotNumber: newMaterialSubLot.LotNumber,
                                                                                locationId: toLocationId,
                                                                                quantity: subLot.Quantity,
                                                                                movementType: StockMovementType.Inbound,
                                                                                eventDate: eventDate));

                transferOrder.RaiseInventoryLog(materialLot, subLot.Quantity, transferOrder.ToWarehouseId);

                subLot.MarkArrived(toLocationId, newMaterialSubLot.MaterialSubLotId);
            }

            transferOrder.MarkArrived(request.ReceivedByEmployeeId);
            _transferOrderRepository.Update(transferOrder);

            await _transferOrderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            return await _mediator.Send(new GetTransferByIdQuery(transferOrder.TransferId), cancellationToken);
        }
    }
}
