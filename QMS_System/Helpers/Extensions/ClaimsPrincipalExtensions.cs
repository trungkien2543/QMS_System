using QMS_System.Exceptions;
using System.Security.Claims;

namespace QMS_System.Helpers.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        // Lấy Id tài khoản từ claim của token; không hợp lệ thì trả 400 qua GlobalExceptionHandler
        public static int GetAccountId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id)
                ? id
                : throw new BadRequestException("Không xác định được tài khoản đăng nhập");
        }

        // Lấy UnitCode từ claim
        public static string GetUnitCode(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue("unitCode");

            return !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new BadRequestException("Không xác định được đơn vị của tài khoản");
        }
    }
}
