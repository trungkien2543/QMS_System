using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Helpers;
using QMS_System.Services;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Ticket;
using QMS_System.ViewModels;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketController : ControllerBase
    {
        private const string XlsxContentType =
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly ITicketSvc _ticketSvc;

        public TicketController(ITicketSvc ticketSvc)
        {
            _ticketSvc = ticketSvc;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResponse<TicketResponse>>>> GetList(
            [FromQuery] PagingRequest paging,
            [FromQuery] TicketFilter filter)
        {
            var result = await _ticketSvc.GetListAsync(paging, filter, User.GetUnitCode());
            return Ok(ApiResponse<PagedResponse<TicketResponse>>.Ok(result));
        }

        [HttpGet("export")]
        public async Task<IActionResult> Export([FromQuery] TicketFilter filter)
        {
            var bytes = await _ticketSvc.ExportAsync(filter, User.GetUnitCode());

            var vnNow = DateTimeOffset.UtcNow.ToOffset(WorkingTime.VnOffset);
            var fileName = $"DanhSachPhieu_{vnNow:yyyyMMdd_HHmmss}.xlsx";

            return File(bytes, XlsxContentType, fileName);
        }

        [HttpPost]
        public async Task<IActionResult> CreateManual([FromBody] CreateTicketRequest request)
        {
            var result = await _ticketSvc.CreateManualAsync(request, User.GetUnitCode());

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<TicketResponse>.Ok(result, "Cấp số thành công", StatusCodes.Status201Created));
        }

        [HttpPost("{id:long}/call")]
        public async Task<IActionResult> Call(long id)
        {
            var data = await _ticketSvc.CallAsync(User.GetAccountId(), id);
            return Ok(ApiResponse<CallTicketResponse>.Ok(data, "Gọi số thành công"));
        }
    }
}
