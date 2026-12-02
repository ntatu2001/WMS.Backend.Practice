using WMS.Practice.Application.Commands.MaterialCommands.MaterialSubLots;

namespace WMS.Practice.Application.Commands.MaterialCommands.MaterialLots
{
    public class CreateMaterialLotCommand : IRequest<bool>
    {
        public string WarehouseId { get; set; }
        public string LotStatus { get; set; }
        public string MaterialId { get; set; }
        public double ExisitingQuantity { get; set; }
        public List<CreateMaterialLotPropertyCommand> Properties { get; set; }
        public List<CreateMaterialSubLotCommand> SubLots { get; set; }

        public CreateMaterialLotCommand(string warehouseId, string lotStatus, string materialId, double exisitingQuantity, List<CreateMaterialLotPropertyCommand> properties, List<CreateMaterialSubLotCommand> subLots)
        {
            WarehouseId = warehouseId;
            LotStatus = lotStatus;
            MaterialId = materialId;
            ExisitingQuantity = exisitingQuantity;
            Properties = properties;
            SubLots = subLots;
        }
    }
}
