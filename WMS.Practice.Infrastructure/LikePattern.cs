namespace WMS.Practice.Infrastructure
{
    /// <summary>
    /// Builds patterns for EF.Functions.ILike (case-insensitive search on PostgreSQL).
    /// </summary>
    public static class LikePattern
    {
        public const string Escape = @"\";

        // Wildcards typed by the user are matched literally.
        public static string Contains(string value) =>
            "%" + value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";
    }
}
