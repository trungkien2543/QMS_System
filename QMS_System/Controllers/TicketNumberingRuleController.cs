using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.TicketNumberRule;
using QMS_System.ViewModels;
using QMS_System.Helpers.Extensions;
using QMS_System.Constants;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/ticket-numbering-rules")]
    [Authorize]
    public class TicketNumberingRuleController : ControllerBase
    {
        private readonly ITicketNumberingRuleSvc _svc;

        public TicketNumberingRuleController(ITicketNumberingRuleSvc svc) => _svc = svc;

        [HttpGet]
        [Authorize(Policy = Permissions.TicketNumberingRulePermission.View)]
        public async Task<IActionResult> GetList(
            [FromQuery] PagingRequest paging, [FromQuery] TicketNumberingRuleFilter filter)
        {
            var data = await _svc.GetListAsync(paging, filter, User.GetUnitCode());
            return Ok(ApiResponse<PagedResponse<TicketNumberingRuleResponse>>.Ok(data));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = Permissions.TicketNumberingRulePermission.View)]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _svc.GetByIdAsync(id, User.GetUnitCode());
            return Ok(ApiResponse<TicketNumberingRuleResponse>.Ok(data));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.TicketNumberingRulePermission.Create)]
        public async Task<IActionResult> Create([FromBody] CreateTicketNumberingRuleRequest request)
        {
            var data = await _svc.CreateAsync(request, User.GetUnitCode());
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<TicketNumberingRuleResponse>.Ok(
                    data, "Tạo quy tắc cấp số thành công", StatusCodes.Status201Created));
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = Permissions.TicketNumberingRulePermission.Update)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateTicketNumberingRuleRequest request)
        {
            var data = await _svc.UpdateAsync(id, request, User.GetUnitCode());
            return Ok(ApiResponse<TicketNumberingRuleResponse>.Ok(data, "Cập nhật quy tắc cấp số thành công"));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = Permissions.TicketNumberingRulePermission.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            await _svc.DeleteAsync(id, User.GetUnitCode());
            return Ok(ApiResponse<object>.Ok(null, "Xóa quy tắc cấp số thành công"));
        }

        [HttpGet("preview/{code}")]
        [Authorize(Policy = Permissions.TicketNumberingRulePermission.View)]
        public async Task<IActionResult> Preview(string code)
        {
            var data = await _svc.PreviewAsync(code);
            return Ok(ApiResponse<PreviewTicketNumberingResponse>.Ok(data));
        }
    }
}
