namespace WMS.Practice.Application.Commands.TransferCommands.TransferOrders
{
    public class CancelTransferCommandHandler : IRequestHandler<CancelTransferCommand, TransferOrderDTO>
    {
        private readonly ITransferOrderRepository _transferOrderRepository;
        private readonly IMaterialSubLotRepository _materialSubLotRepository;
        private readonly IStockLocationHistoryRepository _stockLocationHistoryRepository;
        private readonly IMediator _mediator;

        public CancelTransferCommandHandler(ITransferOrderRepository transferOrderRepository, IMaterialSubLotRepository materialSubLotRepository,
                                            IStockLocationHistoryRepository stockLocationHistoryRepository, IMediator mediator)
        {
            _transferOrderRepository = transferOrderRepository;
            _materialSubLotRepository = materialSubLotRepository;
            _stockLocationHistoryRepository = stockLocationHistoryRepository;
            _mediator = mediator;
        }

        public async Task<TransferOrderDTO> Handle(CancelTransferCommand request, CancellationToken cancellationToken)
        {
            var transferOrder = await _transferOrderRepository.GetTransferByIdAsync(request.TransferId)
                             ?? throw new EntityNotFoundException(nameof(TransferOrder), request.TransferId);

            if (transferOrder.IsDone() || transferOrder.IsCancelled())
                throw new InvalidTransferStatusException(transferOrder.TransferId, transferOrder.Status.ToString(),
                                                         $"{TransferStatus.Pending} or {TransferStatus.InTransit}");

            if (transferOrder.IsInTransit())
            {
                var eventDate = DateTime.UtcNow;

                foreach (var subLot in transferOrder.GetAllSubLots())
                {
                    var materialSubLot = await _materialSubLotRepository.GetMaterialSubLotByIdAsync(subLot.MaterialSubLotId)
                                      ?? throw new EntityNotFoundException(nameof(MaterialSubLot), subLot.MaterialSubLotId);

                    materialSubLot.UpdateExistingQuantity(materialSubLot.ExistingQuantity + subLot.Quantity);
                    _materialSubLotRepository.Update(materialSubLot);

                    _stockLocationHistoryRepository.Create(new StockLocationHistory(stockLocationHistoryId: Guid.NewGuid().ToString(),
                                                                                    materialSubLotId: materialSubLot.MaterialSubLotId,
                                                                                    lotNumber: materialSubLot.LotNumber,
                                                                                    locationId: subLot.FromLocationId,
                                                                                    quantity: subLot.Quantity,
                                                                                    movementType: StockMovementType.Inbound,
                                                                                    eventDate: eventDate));

                    transferOrder.RaiseInventoryLog(materialSubLot.MaterialLot, subLot.Quantity, transferOrder.FromWarehouseId);
                }
            }

            transferOrder.MarkCancelled(request.Reason);
            _transferOrderRepository.Update(transferOrder);

            await _transferOrderRepository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            return await _mediator.Send(new GetTransferByIdQuery(transferOrder.TransferId), cancellationToken);
        }
    }
}
