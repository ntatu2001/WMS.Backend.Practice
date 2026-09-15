namespace WMS.Practice.Application.Exceptions
{
    [Serializable]
    public class IncompleteArrivalPlacementException : Exception
    {
        public List<string>? MissingTransferSubLotIds { get; set; }

        public IncompleteArrivalPlacementException(List<string> missingTransferSubLotIds) :
            this($"ConfirmArrival is missing a placement for sub-lot(s): {string.Join(", ", missingTransferSubLotIds)}.")
        {
            MissingTransferSubLotIds = missingTransferSubLotIds;
        }

        public IncompleteArrivalPlacementException(string? message, Exception? innerException) : base(message, innerException)
        {

        }

        public IncompleteArrivalPlacementException(string message) : base(message)
        {

        }

        protected IncompleteArrivalPlacementException(SerializationInfo serializationInfo, StreamingContext streamingContext)
        {

        }
    }
}
