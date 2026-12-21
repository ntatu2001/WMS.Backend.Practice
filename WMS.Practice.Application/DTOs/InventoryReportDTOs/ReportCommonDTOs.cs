namespace WMS.Practice.Application.DTOs.InventoryReportDTOs
{
    /// <summary>Base of a row read with <c>count(*) OVER () AS TotalMatched</c>. The count is not serialised.</summary>
    public class CountedRow
    {
        [JsonIgnore]
        public long TotalMatched { get; set; }
    }

    /// <summary>Standard list response: the number of matches, whether <c>limit</c> cut it, and the rows.</summary>
    public class ReportPageDTO<T>
    {
        public long TotalMatched { get; set; }
        public bool Truncated { get; set; }
        public List<T> Rows { get; set; } = new();
    }
}
