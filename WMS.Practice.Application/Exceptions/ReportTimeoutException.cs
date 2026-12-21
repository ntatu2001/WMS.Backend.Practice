namespace WMS.Practice.Application.Exceptions
{
    /// <summary>A report query exceeded its statement timeout. Mapped to HTTP 408, never to a partial result.</summary>
    public class ReportTimeoutException : Exception
    {
        public ReportTimeoutException(int timeoutMs, Exception? inner = null)
            : base($"The report query took longer than {timeoutMs} ms and was cancelled. Narrow the filters and try again.", inner)
        {
        }
    }
}
