namespace WMS.Practice.Application.ErrorNotifications.ErrorDetails
{
    public class InsufficientQuantityErrorDetail
    {
        public string? MaterialSubLotId { get; set; }
        public double Requested { get; set; }
        public double Available { get; set; }

        public InsufficientQuantityErrorDetail(string? materialSubLotId, double requested, double available)
        {
            MaterialSubLotId = materialSubLotId;
            Requested = requested;
            Available = available;
        }
    }
}
