using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Auth;
using QMS_System.ViewModels;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthSvc _authSvc;

        public AuthController(IAuthSvc authSvc)
        {
            _authSvc = authSvc;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponse<LoginResult>>> Login([FromBody] Login model)
        {
            var result = await _authSvc.LoginAsync(model);
            return Ok(ApiResponse<LoginResult>.Ok(result, "Đăng nhập thành công"));
        }


        // Bước 1: gửi mail chứa link đổi mật khẩu
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponse<object>>> ForgotPassword(
            [FromBody] ForgotPassword model)
        {
            await _authSvc.ForgotPasswordAsync(model);
            return Ok(ApiResponse<object>.Ok(
                null,
                "Nếu tài khoản tồn tại, link đổi mật khẩu đã được gửi về email của tài khoản"));
        }

        // Bước 2: người dùng mở link, nhập mật khẩu mới
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiResponse<object>>> ResetPassword(
            [FromBody] ConfirmForgotPassword model)
        {
            await _authSvc.ConfirmForgotPasswordAsync(model);
            return Ok(ApiResponse<object>.Ok(null, "Đặt lại mật khẩu thành công"));
        }
    }
}
