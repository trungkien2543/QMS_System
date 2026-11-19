using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Exceptions;
using QMS_System.ViewModels;

namespace QMS_System.Handlers
{
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, message) = exception switch
            {
                AppException appEx => (appEx.StatusCode, appEx.Message),
                // Lỗi hệ thống: không trả message gốc ra ngoài
                _ => (StatusCodes.Status500InternalServerError, "Đã xảy ra lỗi hệ thống")
            };

            if (statusCode >= StatusCodes.Status500InternalServerError)
                logger.LogError(exception, "Unhandled exception tại {Path}", httpContext.Request.Path);
            else
                logger.LogWarning("{Type}: {Message}", exception.GetType().Name, exception.Message);

            httpContext.Response.StatusCode = statusCode;

            await httpContext.Response.WriteAsJsonAsync(
                ApiResponse<object>.Error(statusCode, message), cancellationToken);

            return true;
        }
    }
}
