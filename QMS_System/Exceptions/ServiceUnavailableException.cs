namespace QMS_System.Exceptions
{
    public class ServiceUnavailableException : AppException
    {
        public ServiceUnavailableException(string message) : base(StatusCodes.Status503ServiceUnavailable, message) { }
    }
}
