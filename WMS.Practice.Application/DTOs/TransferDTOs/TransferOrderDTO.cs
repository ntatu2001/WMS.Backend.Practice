namespace WMS.Practice.Application.DTOs.TransferDTOs
{
    public class TransferOrderDTO
    {
        public string TransferId { get; set; }
        public DateTime TransferDate { get; set; }
        public string FromWarehouseId { get; set; }
        public string FromWarehouseName { get; set; }
        public string ToWarehouseId { get; set; }
        public string ToWarehouseName { get; set; }
        public string RequestedByEmployeeId { get; set; }
        public string RequestedByEmployeeName { get; set; }
        public string? ReceivedByEmployeeId { get; set; }
        public string? ReceivedByEmployeeName { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TransferStatus Status { get; set; }
        public string Note { get; set; }
        public DateTime? DepartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<TransferEntryDTO> Entries { get; set; }

        public TransferOrderDTO()
        {
        }

        public TransferOrderDTO(string transferId, DateTime transferDate, string fromWarehouseId, string fromWarehouseName,
                                string toWarehouseId, string toWarehouseName, string requestedByEmployeeId, string requestedByEmployeeName,
                                string? receivedByEmployeeId, string? receivedByEmployeeName, TransferStatus status, string note,
                                DateTime? departedAt, DateTime? completedAt, List<TransferEntryDTO> entries)
        {
            TransferId = transferId;
            TransferDate = transferDate;
            FromWarehouseId = fromWarehouseId;
            FromWarehouseName = fromWarehouseName;
            ToWarehouseId = toWarehouseId;
            ToWarehouseName = toWarehouseName;
            RequestedByEmployeeId = requestedByEmployeeId;
            RequestedByEmployeeName = requestedByEmployeeName;
            ReceivedByEmployeeId = receivedByEmployeeId;
            ReceivedByEmployeeName = receivedByEmployeeName;
            Status = status;
            Note = note;
            DepartedAt = departedAt;
            CompletedAt = completedAt;
            Entries = entries;
        }
    }
}
