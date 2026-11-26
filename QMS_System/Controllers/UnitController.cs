using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services;
using QMS_System.ViewModels.Unit;
using QMS_System.ViewModels;
using QMS_System.Constants;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UnitController : ControllerBase
    {
        private readonly IUnitSvc _unitSvc;

        public UnitController(IUnitSvc unitSvc)
        {
            _unitSvc = unitSvc;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.UnitPermission.View)]
        public async Task<IActionResult> GetAll()
        {
            var data = await _unitSvc.GetAllAsync();
            return Ok(ApiResponse<List<GetUnitResponse>>.Ok(data));
        }

        [HttpGet("{code}")]
        [Authorize(Policy = Permissions.UnitPermission.View)]
        public async Task<IActionResult> GetByCode(string code)
        {
            var data = await _unitSvc.GetByCodeAsync(code);
            return Ok(ApiResponse<GetUnitResponse>.Ok(data));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.UnitPermission.Create)]
        public async Task<IActionResult> Create([FromBody] CreateUnitRequest model)
        {
            var data = await _unitSvc.CreateAsync(model);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<GetUnitResponse>.Ok(data, "Tạo đơn vị thành công", StatusCodes.Status201Created));
        }

        [HttpPatch("{code}")]
        [Authorize(Policy = Permissions.UnitPermission.Update)]
        public async Task<IActionResult> Update(string code, [FromBody] UpdateUnitRequest model)
        {
            var data = await _unitSvc.UpdateAsync(code, model);
            return Ok(ApiResponse<GetUnitResponse>.Ok(data, "Cập nhật đơn vị thành công"));
        }

        [HttpDelete("{code}")]
        [Authorize(Policy = Permissions.UnitPermission.Delete)]
        public async Task<IActionResult> Delete(string code)
        {
            await _unitSvc.DeleteAsync(code);
            return Ok(ApiResponse<object>.Ok(null, "Xóa đơn vị thành công"));
        }
    }

}
