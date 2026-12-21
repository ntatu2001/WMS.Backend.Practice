namespace WMS.Practice.Application.Services.Locations
{
    /// <summary>One shared definition of when a location counts as full.</summary>
    public static class LocationFillThresholds
    {
        /// <summary>A location is "full" when its fill rate (percent) reaches this value.</summary>
        public const double FullPercent = 95.0;
    }
}
