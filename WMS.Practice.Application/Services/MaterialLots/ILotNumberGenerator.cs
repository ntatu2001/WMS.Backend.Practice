namespace WMS.Practice.Application.Services.MaterialLots
{
    public interface ILotNumberGenerator
    {
        /// <summary>
        /// Generates the next lot number for the given warehouse in the format
        /// {WarehousePrefix}{yyMMdd}-{seq:D2}, e.g. "BB260919-01".
        /// </summary>
        Task<string> GenerateAsync(string warehouseId, CancellationToken cancellationToken);
    }
}
