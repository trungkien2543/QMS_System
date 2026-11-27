using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Exceptions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;
using System.Security.Claims;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ServiceController : ControllerBase
    {
        private readonly IServiceSvc _serviceSvc;

        public ServiceController(IServiceSvc serviceSvc)
        {
            _serviceSvc = serviceSvc;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResponse<ServiceListResponse>>>> GetList(
            [FromQuery] ServiceListRequest request)
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out var accountId))
                throw new UnauthorizedException("Phiên đăng nhập không hợp lệ");

            var result = await _serviceSvc.GetListAsync(accountId, request);
            return Ok(ApiResponse<PagedResponse<ServiceListResponse>>.Ok(result));
        }
    }
}
