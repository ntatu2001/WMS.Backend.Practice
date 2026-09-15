namespace WMS.Practice.Application.Exceptions
{
    [Serializable]
    public class SameWarehouseTransferException : Exception
    {
        public string? WarehouseId { get; set; }

        public SameWarehouseTransferException(string warehouseId) :
            base($"Cannot create a Transfer within the same warehouse '{warehouseId}'. " +
                $"Use the Storage Map (MoveMaterialSubLot) instead.")
        {
            WarehouseId = warehouseId;
        }

        protected SameWarehouseTransferException(SerializationInfo serializationInfo, StreamingContext streamingContext)
        {

        }
    }
}
