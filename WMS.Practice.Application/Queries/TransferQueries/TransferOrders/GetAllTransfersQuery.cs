namespace WMS.Practice.Application.Queries.TransferQueries.TransferOrders
{
    public class GetAllTransfersQuery : IRequest<QueryResult<TransferOrderSummaryDTO>>
    {
        public TransferStatus? Status { get; set; }
        public string? FromWarehouseId { get; set; }
        public string? ToWarehouseId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? PageNumber { get; set; }
        public int? ItemsPerPage { get; set; }

        public GetAllTransfersQuery(TransferStatus? status = null, string? fromWarehouseId = null, string? toWarehouseId = null,
                                    DateTime? fromDate = null, DateTime? toDate = null, int? pageNumber = null, int? itemsPerPage = null)
        {
            Status = status;
            FromWarehouseId = fromWarehouseId;
            ToWarehouseId = toWarehouseId;
            FromDate = fromDate;
            ToDate = toDate;
            PageNumber = pageNumber;
            ItemsPerPage = itemsPerPage;
        }
    }
}
