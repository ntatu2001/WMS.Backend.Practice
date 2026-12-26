namespace WMS.Practice.Application.DTOs.InventoryIssueDTOs
{
    public class InventoryIssueDTO
    {
        public string InventoryIssueId { get; set; } = null!;
        public DateTime IssueDate { get; set; }


        [JsonConverter(typeof(JsonStringEnumConverter))]
        public IssueStatus IssueStatus { get; set; }
        public string CustomerName { get; set; } = null!;
        public string EmployeeName { get; set; } = null!;
        public string WarehouseName { get; set; } = null!;
        public List<InventoryIssueEntryDTO> Entries { get; set; } = null!;

        public InventoryIssueDTO()
        {
        }

        public InventoryIssueDTO(string inventoryIssueId, DateTime issueDate, IssueStatus issueStatus, string customerName, 
                                 string employeeName, string warehouseName, List<InventoryIssueEntryDTO> entries)
        {
            InventoryIssueId = inventoryIssueId;
            IssueDate = issueDate;
            IssueStatus = issueStatus;
            CustomerName = customerName;
            EmployeeName = employeeName;
            WarehouseName = warehouseName;
            Entries = entries;
        }

        public void MapName(string customerName, string personName, string warehouseName)
        {
            CustomerName = customerName;
            EmployeeName = personName;
            WarehouseName = warehouseName;
        }

    }
}
