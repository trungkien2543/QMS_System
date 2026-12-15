using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Helpers.Extensions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.FeedbackTemplate;
using QMS_System.ViewModels;
using QMS_System.Constants;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FeedbackTemplateController : ControllerBase
    {
        private readonly IFeedbackTemplateSvc _svc;

        public FeedbackTemplateController(IFeedbackTemplateSvc svc)
        {
            _svc = svc;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.FeedbackTemplatePermission.View)]
        public async Task<IActionResult> GetList(
            [FromQuery] PagingRequest paging, [FromQuery] FeedbackTemplateFilter filter)
        {
            var result = await _svc.GetListAsync(User.GetUnitCode(), paging, filter);
            return Ok(ApiResponse<PagedResponse<FeedbackTemplateResponse>>.Ok(result));
        }

        [HttpGet("{code}")]
        [Authorize(Policy = Permissions.FeedbackTemplatePermission.View)]
        public async Task<IActionResult> GetByCode(string code)
        {
            var result = await _svc.GetByCodeAsync(User.GetUnitCode(), code);
            return Ok(ApiResponse<FeedbackTemplateResponse>.Ok(result));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.FeedbackTemplatePermission.Create)]
        public async Task<IActionResult> Create([FromBody] FeedbackTemplateCreateRequest request)
        {
            var result = await _svc.CreateAsync(User.GetUnitCode(), request);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<FeedbackTemplateResponse>.Ok(result, "Tạo mẫu đánh giá thành công", StatusCodes.Status201Created));
        }

        [HttpPut("{code}")]
        [Authorize(Policy = Permissions.FeedbackTemplatePermission.Update)]
        public async Task<IActionResult> Update(string code, [FromBody] FeedbackTemplateUpdateRequest request)
        {
            var result = await _svc.UpdateAsync(User.GetUnitCode(), code, request);
            return Ok(ApiResponse<FeedbackTemplateResponse>.Ok(result, "Cập nhật mẫu đánh giá thành công"));
        }

        [HttpDelete("{code}")]
        [Authorize(Policy = Permissions.FeedbackTemplatePermission.Delete)]
        public async Task<IActionResult> Delete(string code)
        {
            await _svc.DeleteAsync(User.GetUnitCode(), code);
            return Ok(ApiResponse<object>.Ok(null, "Xóa mẫu đánh giá thành công"));
        }
    }
}
