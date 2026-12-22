using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Customer;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CustomerController : ControllerBase
    {
        private readonly ICustomerSvc _customerSvc;

        public CustomerController(ICustomerSvc customerSvc)
        {
            _customerSvc = customerSvc;
        }

        [HttpGet]
        public async Task<IActionResult> GetList(
            [FromQuery] PagingRequest paging, [FromQuery] CustomerFilterRequest filter)
        {
            var result = await _customerSvc.GetListAsync(paging, filter);

            return Ok(ApiResponse<PagedResponse<CustomerResponse>>.Ok(result));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetDetail(int id)
        {
            var result = await _customerSvc.GetDetailAsync(id);

            return Ok(ApiResponse<CustomerDetailResponse>.Ok(result));
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterCustomerRequest request)
        {
            await _customerSvc.RegisterAsync(request);

            return Ok(ApiResponse<object>.Ok(null, "Đã gửi mã OTP đến email của bạn"));
        }

        [AllowAnonymous]
        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            await _customerSvc.VerifyAsync(request);

            return Ok(ApiResponse<object>.Ok(null, "Kích hoạt tài khoản thành công"));
        }

        [AllowAnonymous]
        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request)
        {
            await _customerSvc.ResendAsync(request);

            return Ok(ApiResponse<object>.Ok(null, "Đã gửi lại mã OTP"));
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginCustomerRequest request)
        {
            var result = await _customerSvc.LoginAsync(request);

            return Ok(ApiResponse<LoginCustomerResponse>.Ok(result));
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordCustomerRequest request)
        {
            await _customerSvc.ForgotPasswordAsync(request);

            return Ok(ApiResponse<object>.Ok(null, "Nếu email đã đăng ký, link đổi mật khẩu sẽ được gửi đến email"));
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCustomerRequest request)
        {
            await _customerSvc.ResetPasswordAsync(request);

            return Ok(ApiResponse<object>.Ok(null, "Đổi mật khẩu thành công"));
        }
    }
}