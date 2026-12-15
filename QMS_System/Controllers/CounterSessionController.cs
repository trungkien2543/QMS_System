using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.CounterSession;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Counter;
using QMS_System.Helpers.Extensions;
using Microsoft.AspNetCore.Authorization;
using QMS_System.Constants;

namespace QMS_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CounterSessionController : ControllerBase
    {
        private readonly ICounterSessionSvc _counterSessionSvc;

        public CounterSessionController(ICounterSessionSvc counterSessionSvc)
        {
            _counterSessionSvc = counterSessionSvc;
        }

        [HttpGet("my-counters")]
        [Authorize(Policy = Permissions.CounterSessionPermission.View)]
        public async Task<IActionResult> GetMyCounters()
        {
            var data = await _counterSessionSvc.GetMyCountersAsync(User.GetAccountId());
            return Ok(ApiResponse<List<MyCounterResponse>>.Ok(data));
        }

        [HttpPost("{code}/open")]
        [Authorize(Policy = Permissions.CounterSessionPermission.Open)]
        public async Task<IActionResult> Open(string code)
        {
            var data = await _counterSessionSvc.OpenAsync(User.GetAccountId(), code);
            return Ok(ApiResponse<OpenCounterSessionResponse>.Ok(data, "Mở phiên làm việc thành công"));
        }

        [HttpPut("receiving/{isReceiving:bool}")]
        [Authorize(Policy = Permissions.CounterSessionPermission.SetReceiving)]
        public async Task<IActionResult> SetReceiving(bool isReceiving)
        {
            var data = await _counterSessionSvc.SetReceivingAsync(User.GetAccountId(), isReceiving);
            return Ok(ApiResponse<CounterReceivingResponse>.Ok(
                data, isReceiving ? "Quầy đã nhận số trở lại" : "Quầy đã ngưng nhận số"));
        }
    }
}
