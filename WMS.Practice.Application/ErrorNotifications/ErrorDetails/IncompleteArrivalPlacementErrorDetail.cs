namespace WMS.Practice.Application.ErrorNotifications.ErrorDetails
{
    public class IncompleteArrivalPlacementErrorDetail
    {
        public List<string>? MissingTransferSubLotIds { get; set; }

        public IncompleteArrivalPlacementErrorDetail(List<string>? missingTransferSubLotIds)
        {
            MissingTransferSubLotIds = missingTransferSubLotIds;
        }
    }
}
