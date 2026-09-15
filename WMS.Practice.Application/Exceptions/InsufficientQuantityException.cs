namespace WMS.Practice.Application.Exceptions
{
    [Serializable]
    public class InsufficientQuantityException : Exception
    {
        public string? MaterialSubLotId { get; set; }
        public double Requested { get; set; }
        public double Available { get; set; }

        public InsufficientQuantityException(string materialSubLotId, double requested, double available) :
            this($"MaterialSubLot {materialSubLotId} has only {available} available, but {requested} was requested.")
        {
            MaterialSubLotId = materialSubLotId;
            Requested = requested;
            Available = available;
        }

        public InsufficientQuantityException(string? message, Exception? innerException) : base(message, innerException)
        {

        }

        public InsufficientQuantityException(string message) : base(message)
        {

        }

        protected InsufficientQuantityException(SerializationInfo serializationInfo, StreamingContext streamingContext)
        {

        }
    }
}
