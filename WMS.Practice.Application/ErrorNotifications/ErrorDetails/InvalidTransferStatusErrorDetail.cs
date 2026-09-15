namespace WMS.Practice.Application.ErrorNotifications.ErrorDetails
{
    public class InvalidTransferStatusErrorDetail
    {
        public string? TransferId { get; set; }
        public string? CurrentStatus { get; set; }
        public string? ExpectedStatus { get; set; }

        public InvalidTransferStatusErrorDetail(string? transferId, string? currentStatus, string? expectedStatus)
        {
            TransferId = transferId;
            CurrentStatus = currentStatus;
            ExpectedStatus = expectedStatus;
        }
    }
}
