namespace WMS.Practice.Application.ErrorNotifications.ErrorDetails
{
    public class SameWarehouseTransferErrorDetail
    {
        public string? WarehouseId { get; set; }

        public SameWarehouseTransferErrorDetail(string? warehouseId)
        {
            WarehouseId = warehouseId;
        }
    }
}
