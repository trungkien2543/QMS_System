using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Exceptions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Account;
using QMS_System.ViewModels;
using System.Security.Claims;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize]
    public class AccountController : ControllerBase
    {
        private readonly IAccountSvc _accountSvc;

        public AccountController(IAccountSvc accountSvc)
        {
            _accountSvc = accountSvc;
        }

        // ================= Tự phục vụ (tài khoản đang đăng nhập) =================

        [HttpGet("profile")]
        public async Task<ActionResult<ApiResponse<AccountProfile>>> GetProfile()
        {
            var result = await _accountSvc.GetProfileAsync(GetCurrentAccountId());
            return Ok(ApiResponse<AccountProfile>.Ok(result));
        }

        // multipart/form-data vì có kèm ảnh đại diện
        [HttpPut("profile")]
        public async Task<ActionResult<ApiResponse<AccountProfile>>> UpdateProfile(
            [FromForm] ProfileUpdate model)
        {
            var result = await _accountSvc.UpdateProfileAsync(GetCurrentAccountId(), model);
            return Ok(ApiResponse<AccountProfile>.Ok(result));
        }

        [HttpPut("change-password")]
        public async Task<ActionResult<ApiResponse<object>>> ChangePassword(
            [FromBody] ChangePassword model)
        {
            await _accountSvc.ChangePasswordAsync(GetCurrentAccountId(), model);
            return Ok(ApiResponse<object>.Ok(null, "Đổi mật khẩu thành công"));
        }

        // ================= Quản trị =================
        // TODO: gắn policy/permission phù hợp, ví dụ [Authorize(Policy = "Account.Manage")]

        [HttpGet]
        public async Task<ActionResult<ApiResponse<List<AccountInfo>>>> GetAll()
        {
            var result = await _accountSvc.GetAllAsync();
            return Ok(ApiResponse<List<AccountInfo>>.Ok(result));
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<AccountInfo>>> Create(
            [FromBody] AccountCreate model)
        {
            var result = await _accountSvc.CreateAsync(model);
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<AccountInfo>.Ok(
                    result,
                    "Tạo tài khoản thành công",
                    StatusCodes.Status201Created));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ApiResponse<AccountInfo>>> Update(
            int id, [FromBody] AccountUpdate model)
        {
            var result = await _accountSvc.UpdateAsync(id, model);
            return Ok(ApiResponse<AccountInfo>.Ok(result));
        }

        [HttpPut("{id:int}/reset-password")]
        public async Task<ActionResult<ApiResponse<object>>> ResetPassword(
            int id, [FromBody] ResetPassword model)
        {
            await _accountSvc.ResetPasswordAsync(id, model);
            return Ok(ApiResponse<object>.Ok(null, "Đặt lại mật khẩu thành công"));
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult<ApiResponse<object>>> Delete(int id)
        {
            await _accountSvc.DeleteAsync(id);
            return Ok(ApiResponse<object>.Ok(null, "Xóa tài khoản thành công"));
        }

        // ================= Helper =================

        // Lấy Id tài khoản từ claim của token; không hợp lệ thì trả 400 qua GlobalExceptionHandler
        private int GetCurrentAccountId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id)
                ? id
                : throw new BadRequestException("Không xác định được tài khoản đăng nhập");
        }
    }
}
