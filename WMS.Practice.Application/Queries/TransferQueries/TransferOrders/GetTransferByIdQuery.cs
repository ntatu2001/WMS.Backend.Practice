namespace WMS.Practice.Application.Queries.TransferQueries.TransferOrders
{
    public class GetTransferByIdQuery : IRequest<TransferOrderDTO>
    {
        public string TransferId { get; set; }

        public GetTransferByIdQuery(string transferId)
        {
            TransferId = transferId;
        }
    }
}
