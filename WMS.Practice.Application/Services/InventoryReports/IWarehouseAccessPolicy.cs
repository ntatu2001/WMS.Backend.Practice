namespace WMS.Practice.Application.Services.InventoryReports
{
    /// <summary>
    /// The single place that decides which warehouses a report may read.
    /// Nothing links users to warehouses today, so every user may read all of them.
    /// To restrict users later, change only the implementation registered in Program.cs.
    /// </summary>
    public interface IWarehouseAccessPolicy
    {
        /// <summary>The allowed warehouse ids, or <c>null</c> for "all warehouses".</summary>
        IReadOnlyCollection<string>? AllowedWarehouseIds();
    }

    public class AllWarehousesAccessPolicy : IWarehouseAccessPolicy
    {
        public IReadOnlyCollection<string>? AllowedWarehouseIds() => null;
    }
}
