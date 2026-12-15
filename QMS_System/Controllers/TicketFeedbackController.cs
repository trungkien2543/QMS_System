using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Constants;
using QMS_System.Helpers;
using QMS_System.Helpers.Extensions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Feedback;
using QMS_System.ViewModels.TicketFeedback;
namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketFeedbackController : ControllerBase
    {
        private readonly ITicketFeedbackSvc _svc;

        public TicketFeedbackController(ITicketFeedbackSvc svc)
        {
            _svc = svc;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.View)]
        public async Task<IActionResult> GetList(
            [FromQuery] PagingRequest paging, [FromQuery] TicketFeedbackFilter filter)
        {
            var result = await _svc.GetListAsync(User.GetUnitCode(), paging, filter);
            return Ok(ApiResponse<PagedResponse<TicketFeedbackResponse>>.Ok(result));
        }

        [HttpGet("lookup")]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.View)]
        public async Task<IActionResult> Lookup([FromQuery] TicketFeedbackLookupRequest request)
        {
            var result = await _svc.LookupAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<TicketFeedbackLookupResponse>.Ok(result));
        }

        [HttpGet("export")]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.Export)]
        public async Task<IActionResult> Export([FromQuery] TicketFeedbackFilter filter)
        {
            var bytes = await _svc.ExportAsync(User.GetUnitCode(), filter);
            var fileName = $"danh-gia-{TimeHelper.Now():yyyyMMddHHmmss}.xlsx";

            return File(bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        [HttpGet("{id:long}")]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.View)]
        public async Task<IActionResult> GetById(long id)
        {
            var result = await _svc.GetByIdAsync(User.GetUnitCode(), id);
            return Ok(ApiResponse<TicketFeedbackResponse>.Ok(result));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.Create)]
        public async Task<IActionResult> Create([FromBody] TicketFeedbackCreateRequest request)
        {
            var result = await _svc.CreateAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<TicketFeedbackResponse>.Ok(result, "Gửi đánh giá thành công"));
        }

        [HttpPut("{id:long}")]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.Update)]
        public async Task<IActionResult> Update(long id, [FromBody] TicketFeedbackUpdateRequest request)
        {
            var result = await _svc.UpdateAsync(User.GetUnitCode(), id, request);
            return Ok(ApiResponse<TicketFeedbackResponse>.Ok(result, "Cập nhật đánh giá thành công"));
        }

        [HttpDelete("{id:long}")]
        [Authorize(Policy = Permissions.TicketFeedbackPermission.Delete)]
        public async Task<IActionResult> Delete(long id)
        {
            await _svc.DeleteAsync(User.GetUnitCode(), id);
            return Ok(ApiResponse<object>.Ok(null, "Xóa đánh giá thành công"));
        }
    }
}