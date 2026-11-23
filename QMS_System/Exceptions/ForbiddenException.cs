namespace QMS_System.Exceptions
{
    public class ForbiddenException : AppException
    {
        public ForbiddenException(string message) : base(StatusCodes.Status403Forbidden, message)
        {
        }
    }
}
