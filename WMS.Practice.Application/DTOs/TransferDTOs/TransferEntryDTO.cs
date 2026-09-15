namespace WMS.Practice.Application.DTOs.TransferDTOs
{
    public class TransferEntryDTO
    {
        public string TransferEntryId { get; set; }
        public string MaterialId { get; set; }
        public string MaterialName { get; set; }
        public double TotalQuantity { get; set; }
        public List<TransferSubLotDTO> SubLots { get; set; }
    }
}
