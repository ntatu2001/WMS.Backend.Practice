namespace WMS.Practice.Application.Exceptions
{
    [Serializable]
    public class InvalidTransferStatusException : Exception
    {
        public string? TransferId { get; set; }
        public string? CurrentStatus { get; set; }
        public string? ExpectedStatus { get; set; }

        public InvalidTransferStatusException(string transferId, string currentStatus, string expectedStatus) :
            this($"Transfer {transferId} is currently '{currentStatus}', but this action requires '{expectedStatus}'.")
        {
            TransferId = transferId;
            CurrentStatus = currentStatus;
            ExpectedStatus = expectedStatus;
        }

        public InvalidTransferStatusException(string? message, Exception? innerException) : base(message, innerException)
        {

        }

        public InvalidTransferStatusException(string message) : base(message)
        {

        }

        protected InvalidTransferStatusException(SerializationInfo serializationInfo, StreamingContext streamingContext)
        {

        }
    }
}
