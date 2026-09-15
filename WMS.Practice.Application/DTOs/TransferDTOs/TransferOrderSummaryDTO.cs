namespace WMS.Practice.Application.DTOs.TransferDTOs
{
    public class TransferOrderSummaryDTO
    {
        public string TransferId { get; set; }
        public DateTime TransferDate { get; set; }
        public string FromWarehouseId { get; set; }
        public string FromWarehouseName { get; set; }
        public string ToWarehouseId { get; set; }
        public string ToWarehouseName { get; set; }
        public string RequestedByEmployeeId { get; set; }
        public string? ReceivedByEmployeeId { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TransferStatus Status { get; set; }
        public string Note { get; set; }

        public TransferOrderSummaryDTO(string transferId, DateTime transferDate, string fromWarehouseId, string fromWarehouseName,
                                       string toWarehouseId, string toWarehouseName, string requestedByEmployeeId,
                                       string? receivedByEmployeeId, TransferStatus status, string note)
        {
            TransferId = transferId;
            TransferDate = transferDate;
            FromWarehouseId = fromWarehouseId;
            FromWarehouseName = fromWarehouseName;
            ToWarehouseId = toWarehouseId;
            ToWarehouseName = toWarehouseName;
            RequestedByEmployeeId = requestedByEmployeeId;
            ReceivedByEmployeeId = receivedByEmployeeId;
            Status = status;
            Note = note;
        }
    }
}
