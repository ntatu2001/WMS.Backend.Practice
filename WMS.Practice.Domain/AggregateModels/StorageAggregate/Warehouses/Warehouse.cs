using System.Text.RegularExpressions;

namespace WMS.Practice.Domain.AggregateModels.StorageAggregate
{
    public class Warehouse : Entity, IAggregateModel
    {
        #region Properties
        public string WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public List<Location> Locations { get; set; } = null!;
        public List<WarehouseProperty> Properties { get; set; }
        public List<InventoryReceipt> InventoryReceipts { get; set; } = null!;
        public List<InventoryIssue> InventoryIssues { get; set; } = null!;
        public List<StockTake> StockTakes { get; set; } = null!;
        public List<InventoryLog> InventoryLogs { get; set; } = null!;

        #endregion

        #region Constructor

        public Warehouse(string warehouseId, string warehouseName)
        {
            WarehouseId = warehouseId;
            WarehouseName = warehouseName;
            Properties = new List<WarehouseProperty>();
        }

        #endregion

        #region Update Methods

        public void UpdateWarehouse(string warehouseId, string warehouseName)
        {
            WarehouseId = warehouseId;
            WarehouseName = warehouseName;
        }

        #endregion

        #region Retrieval Methods

        public string GetMaterialClassId()
        {
            var match = Regex.Match(WarehouseId, @"^\D+");
            return match.Success ? match.Value : string.Empty;
        }

        #endregion
    }
}
