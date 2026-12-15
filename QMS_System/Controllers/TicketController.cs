using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Helpers;
using QMS_System.Services;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Ticket;
using QMS_System.ViewModels;
using QMS_System.Helpers.Extensions;
using QMS_System.Models;
using QMS_System.Constants;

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
        [Authorize(Policy = Permissions.TicketPermission.View)]
        public async Task<ActionResult<ApiResponse<PagedResponse<TicketResponse>>>> GetList(
            [FromQuery] PagingRequest paging,
            [FromQuery] TicketFilter filter)
        {
            var result = await _ticketSvc.GetListAsync(paging, filter, User.GetUnitCode());
            return Ok(ApiResponse<PagedResponse<TicketResponse>>.Ok(result));
        }

        [HttpGet("distribution")]
        [Authorize(Policy = Permissions.TicketPermission.View)]
        public async Task<ActionResult<List<TicketDistributionResponse>>> GetTicketDistribution([FromQuery] TicketDistributionType groupBy = TicketDistributionType.Hour)
        {
            return Ok(await _ticketSvc.GetTicketDistribution(User.GetUnitCode(), groupBy));
        }


        [HttpGet("export")]
        [Authorize(Policy = Permissions.TicketPermission.Export)]
        public async Task<IActionResult> Export([FromQuery] TicketFilter filter)
        {
            var bytes = await _ticketSvc.ExportAsync(filter, User.GetUnitCode());

            var vnNow = TimeHelper.Now();
            var fileName = $"DanhSachPhieu_{vnNow:yyyyMMdd_HHmmss}.xlsx";

            return File(bytes, XlsxContentType, fileName);
        }

        [HttpPost]
        [Authorize(Policy = Permissions.TicketPermission.Create)]
        public async Task<IActionResult> CreateManual([FromBody] CreateTicketRequest request)
        {
            var result = await _ticketSvc.CreateManualAsync(request, User.GetUnitCode());

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<TicketResponse>.Ok(result, "Cấp số thành công", StatusCodes.Status201Created));
        }

        [HttpPost("{id:long}/call")]
        [Authorize(Policy = Permissions.TicketPermission.Handle)]
        public async Task<IActionResult> Call(long id)
        {
            var data = await _ticketSvc.CallAsync(User.GetAccountId(), id);
            return Ok(ApiResponse<CallTicketResponse>.Ok(data, "Gọi số thành công"));
        }

        [HttpPost("call-next")]
        [Authorize(Policy = Permissions.TicketPermission.Handle)]
        public async Task<IActionResult> CallNext()
        {
            var data = await _ticketSvc.CallNextAsync(User.GetAccountId());
            return Ok(ApiResponse<CallTicketResponse>.Ok(data, "Gọi số thành công"));
        }

        [HttpPost("complete")]
        [Authorize(Policy = Permissions.TicketPermission.Handle)]
        public async Task<IActionResult> Complete()
        {
            var data = await _ticketSvc.CompleteAsync(User.GetAccountId());
            return Ok(ApiResponse<TicketFinishResponse>.Ok(data, "Hoàn thành phiếu thành công"));
        }

        [HttpPost("skip")]
        [Authorize(Policy = Permissions.TicketPermission.Handle)]
        public async Task<IActionResult> Skip()
        {
            var data = await _ticketSvc.SkipAsync(User.GetAccountId());
            return Ok(ApiResponse<TicketFinishResponse>.Ok(data, "Đã bỏ qua số, khách vắng mặt"));
        }

        [HttpPost("{code}/recall")]
        [Authorize(Policy = Permissions.TicketPermission.Handle)]
        public async Task<IActionResult> Recall(string code)
        {
            var data = await _ticketSvc.RecallAsync(User.GetAccountId(), code);
            return Ok(ApiResponse<CallTicketResponse>.Ok(data, "Gọi lại số thành công"));
        }

        [HttpPost("{id:long}/priority")]
        [Authorize(Policy = Permissions.TicketPermission.SetPriority)]
        public async Task<IActionResult> SetPriority(long id)
        {
            var data = await _ticketSvc.SetPriorityAsync(User.GetUnitCode(), id);
            return Ok(ApiResponse<SetTicketPriorityResponse>.Ok(data, "Đã đặt số thành số ưu tiên"));
        }
    }
}
