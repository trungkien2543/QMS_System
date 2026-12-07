using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Helpers;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.CounterSession;
using QMS_System.ViewModels;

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
        public async Task<IActionResult> GetMyCounters()
        {
            var data = await _counterSessionSvc.GetMyCountersAsync(User.GetAccountId());
            return Ok(ApiResponse<List<MyCounterResponse>>.Ok(data));
        }

        [HttpPost("{code}/open")]
        public async Task<IActionResult> Open(string code)
        {
            var data = await _counterSessionSvc.OpenAsync(User.GetAccountId(), code);
            return Ok(ApiResponse<OpenCounterSessionResponse>.Ok(data, "Mở phiên làm việc thành công"));
        }
    }
}
