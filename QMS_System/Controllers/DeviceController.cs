using Microsoft.AspNetCore.Mvc;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Device;
using QMS_System.ViewModels;
using QMS_System.Helpers;
using Microsoft.AspNetCore.Authorization;
using QMS_System.Authorization;
using QMS_System.Constants;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/devices")]
    public class DeviceController : ControllerBase
    {
        private readonly IDeviceSvc _deviceSvc;

        public DeviceController(IDeviceSvc deviceSvc)
        {
            _deviceSvc = deviceSvc;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.DevicePermission.View)]
        public async Task<ActionResult<ApiResponse<PagedResponse<DeviceResponse>>>> GetList(
             [FromQuery] DeviceFilterRequest request)
        {
            var result = await _deviceSvc.GetListAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<PagedResponse<DeviceResponse>>.Ok(result));
        }

        [HttpGet("{code}")]
        [Authorize(Policy = Permissions.DevicePermission.View)]
        public async Task<ActionResult<ApiResponse<DeviceResponse>>> GetByCode(string code)
        {
            var result = await _deviceSvc.GetByCodeAsync(User.GetUnitCode(), code);
            return Ok(ApiResponse<DeviceResponse>.Ok(result));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.DevicePermission.Create)]
        public async Task<ActionResult<ApiResponse<DeviceResponse>>> Create([FromBody] CreateDeviceRequest request)
        {
            var result = await _deviceSvc.CreateAsync(User.GetUnitCode(), request);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<DeviceResponse>.Ok(result, "Tạo thiết bị thành công", StatusCodes.Status201Created));
        }
    }
}
