using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Helpers.Extensions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.FeedbackSetting;
using QMS_System.ViewModels;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FeedbackSettingController : ControllerBase
    {
        private readonly IFeedbackSettingSvc _svc;

        public FeedbackSettingController(IFeedbackSettingSvc svc)
        {
            _svc = svc;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var result = await _svc.GetAsync(User.GetUnitCode());
            return Ok(ApiResponse<FeedbackSettingResponse>.Ok(result));
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] FeedbackSettingUpdateRequest request)
        {
            var result = await _svc.UpdateAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<FeedbackSettingResponse>.Ok(result, "Cập nhật cài đặt đánh giá thành công"));
        }
    }
}
