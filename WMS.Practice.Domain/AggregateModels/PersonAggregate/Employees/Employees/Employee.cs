namespace WMS.Practice.Domain.AggregateModels.PersonAggregate
{
    public class Employee : Entity, IAggregateModel
    {
        #region Properties
        public string EmployeeId { get; private set; }
        public string EmployeeName { get; private set; }
        public string EmployeeClassId { get; private set; }
        public EmployeeClass EmployeeClass { get; private set; } = null!;
        public List<EmployeeProperty> Properties { get; private set; }
        public List<InventoryReceipt> InventoryReceipts { get; private set; } = null!;
        public List<InventoryIssue> InventoryIssues { get; private set; } = null!;
        public List<StockTake> StockTakes { get; private set; } = null!;

        #endregion

        #region Constructor

        public Employee(string employeeId, string employeeName, string employeeClassId)
        {
            EmployeeId = employeeId;
            EmployeeName = employeeName;
            EmployeeClassId = employeeClassId;
            Properties = new List<EmployeeProperty>();
        }

        #endregion

        #region Update Methods

        public void AddProperties(List<EmployeeProperty> employeeProperties)
        {
            Properties = employeeProperties;
        }

        public void UpdateEmployeeInfo(string? employeeName)
        {
            EmployeeName = employeeName ?? EmployeeName;
        }

        public bool TryUpdateProperty(string? propertyName, string? propertyValue)
        {
            if (string.IsNullOrEmpty(propertyName)) 
                return false;

            var property = Properties.FirstOrDefault(p => p.PropertyName == propertyName);
            if (property is null)
                return false;

            property.UpdatePropertyValue(propertyValue);
            return true;
        }

        #endregion
    }
}
