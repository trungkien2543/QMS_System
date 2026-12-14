using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Constants;
using QMS_System.Helpers.Extensions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Counter;

namespace QMS_System.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CounterController : ControllerBase
    {
        private readonly ICounterSvc _counterSvc;

        public CounterController(ICounterSvc counterSvc)
        {
            _counterSvc = counterSvc;
        }

        // GET: api/counter
        [HttpGet]
        [Authorize(Policy = Permissions.CounterPermission.View)]
        public async Task<ActionResult<ApiResponse<PagedResponse<CounterListResponse>>>> GetCounters(
            [FromQuery] CounterListRequest request)
        {
            string unitCode = User.GetUnitCode();

            var result = await _counterSvc.GetCountersAsync(request, unitCode);

            return Ok(ApiResponse<PagedResponse<CounterListResponse>>.Ok(result));
        }

        [HttpGet("processing-time")]
        public async Task<ActionResult<List<CounterProcessingResponse>>> GetCounterProcessingTime([FromQuery] CounterProcessingRequest request)
        {
            var accountId = User.GetUnitCode();
            return Ok(await _counterSvc.GetCounterProcessingTime(accountId, request));
        }

        // GET: api/counter/{code}
        // Chi tiết quầy: người được phân công + các stt đã xử lý
        [HttpGet("{code}")]
        [Authorize(Policy = Permissions.CounterPermission.View)]
        public async Task<ActionResult<ApiResponse<CounterDetailResponse>>> GetCounterDetail(string code)
        {
            string unitCode = User.GetUnitCode();

            var result = await _counterSvc.GetCounterDetailAsync(code, unitCode);

            return Ok(ApiResponse<CounterDetailResponse>.Ok(result));
        }

        // POST: api/counter
        [HttpPost]
        [Authorize(Policy = Permissions.CounterPermission.Create)]
        public async Task<IActionResult> CreateCounter([FromBody] CounterCreateRequest request)
        {
            string unitCode = User.GetUnitCode();

            var result = await _counterSvc.CreateCounterAsync(request, unitCode);

            return Ok(ApiResponse<CounterListResponse>.Ok(result, "Tạo quầy thành công"));
        }

        // PUT: api/counter/{code}
        // Cập nhật quầy, không cho đổi mã
        [HttpPut("{code}")]
        [Authorize(Policy = Permissions.CounterPermission.Update)]
        public async Task<IActionResult> UpdateCounter(string code, [FromBody] CounterUpdateRequest request)
        {
            string unitCode = User.GetUnitCode();

            var result = await _counterSvc.UpdateCounterAsync(code, request, unitCode);

            return Ok(ApiResponse<CounterListResponse>.Ok(result, "Cập nhật quầy thành công"));
        }

        // GET: api/counter/{code}/tickets
        // Các stt đã xử lý tại quầy, có phân trang
        [HttpGet("{code}/tickets")]
        [Authorize(Policy = Permissions.CounterPermission.View)]
        public async Task<ActionResult<ApiResponse<PagedResponse<CounterTicketResponse>>>> GetCounterTickets(
            string code, [FromQuery] PagingRequest request)
        {
            string unitCode = User.GetUnitCode();

            var result = await _counterSvc.GetCounterTicketsAsync(code, request, unitCode);

            return Ok(ApiResponse<PagedResponse<CounterTicketResponse>>.Ok(result));
        }
    }
}