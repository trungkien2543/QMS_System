namespace QMS_System.Exceptions
{
    public class TooManyRequestsException : AppException
    {
        public TooManyRequestsException(string message) : base(StatusCodes.Status429TooManyRequests, message) { }
    }
}
