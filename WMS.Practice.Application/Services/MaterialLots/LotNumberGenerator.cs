namespace WMS.Practice.Application.Services.MaterialLots
{
    public class LotNumberGenerator : ILotNumberGenerator
    {
        private readonly IWarehouseRepository _warehouseRepository;
        private readonly ILotCounterRepository _lotCounterRepository;

        public LotNumberGenerator(IWarehouseRepository warehouseRepository, ILotCounterRepository lotCounterRepository)
        {
            _warehouseRepository = warehouseRepository;
            _lotCounterRepository = lotCounterRepository;
        }

        public async Task<string> GenerateAsync(string warehouseId, CancellationToken cancellationToken)
        {
            var warehouse = await _warehouseRepository.GetWarehouseByIdAsync(warehouseId)
                         ?? throw new EntityNotFoundException($"Warehouse with id {warehouseId} could not be found");

            var prefix = warehouse.GetMaterialClassId();
            if (string.IsNullOrEmpty(prefix))
                throw new InvalidDataException("Material class id is null or empty for the warehouse");

            var today = DateTime.Now.ToVietNamTime().Date;
            var sequence = await _lotCounterRepository.GetNextSequenceAsync(prefix, today);

            return $"{prefix}{today:yyMMdd}-{sequence:D2}";
        }
    }
}
