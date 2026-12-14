using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Exceptions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Service;
using QMS_System.ViewModels;
using System.Security.Claims;
using QMS_System.Constants;
using QMS_System.Helpers.Extensions;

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
        [Authorize(Policy = Permissions.ServicePermission.View)]
        public async Task<ActionResult<ApiResponse<PagedResponse<ServiceListResponse>>>> GetList(
            [FromQuery] ServiceListRequest request)
        {
            var result = await _serviceSvc.GetListAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<PagedResponse<ServiceListResponse>>.Ok(result));
        }

        [HttpGet("Dashboard")]
        [Authorize(Policy = Permissions.ServicePermission.View)]
        public async Task<ActionResult<ApiResponse<List<ServiceDashboardResponse>>>> GetCountTicketOfService(
           [FromQuery] ServiceDashboardRequest request)
        {
            var result = await _serviceSvc.GetServiceDashboard(User.GetUnitCode(), request);
            return Ok(ApiResponse<List<ServiceDashboardResponse>>.Ok(result));
        }

        [HttpGet("{code}")]
        [Authorize(Policy = Permissions.ServicePermission.View)]
        public async Task<ActionResult<ApiResponse<ServiceDetailResponse>>> GetDetail(
            string code, [FromQuery] ServiceTicketFilterRequest filter)
        {
            var result = await _serviceSvc.GetDetailAsync(code, filter);
            return Ok(ApiResponse<ServiceDetailResponse>.Ok(result));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.ServicePermission.Create)]
        public async Task<ActionResult<ApiResponse<ServiceListResponse>>> Create(
    [FromForm] ServiceCreateRequest request)
        {
            var result = await _serviceSvc.CreateAsync(User.GetUnitCode(), request);
            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<ServiceListResponse>.Ok(
                    result,
                    "Tạo dịch vụ thành công",
                    StatusCodes.Status201Created));
        }

        [HttpPut("{code}")]
        [Authorize(Policy = Permissions.ServicePermission.Update)]
        public async Task<ActionResult<ApiResponse<ServiceListResponse>>> Update(
            string code, [FromForm] ServiceUpdateRequest request)
        {
            var result = await _serviceSvc.UpdateAsync(User.GetUnitCode(), code, request);
            return Ok(ApiResponse<ServiceListResponse>.Ok(result, "Cập nhật dịch vụ thành công"));
        }
    }
}
