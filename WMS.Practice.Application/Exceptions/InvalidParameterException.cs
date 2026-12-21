namespace WMS.Practice.Application.Exceptions
{
    /// <summary>A request parameter is invalid. The message names the parameter. Mapped to HTTP 400.</summary>
    public class InvalidParameterException : Exception
    {
        public string ParameterName { get; }

        public InvalidParameterException(string parameterName, string message) : base($"Invalid parameter '{parameterName}': {message}")
        {
            ParameterName = parameterName;
        }
    }
}
