namespace WMS.Practice.Application.DTOs.TransferDTOs
{
    public class TransferSubLotDTO
    {
        public string TransferSubLotId { get; set; }
        public string MaterialSubLotId { get; set; }
        public string LotNumber { get; set; }
        public double Quantity { get; set; }
        public string FromLocationId { get; set; }
        public string? ToLocationId { get; set; }
        public string? ToMaterialSubLotId { get; set; }
    }
}
