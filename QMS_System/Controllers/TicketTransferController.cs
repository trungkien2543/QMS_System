using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Constants;
using QMS_System.Helpers.Extensions;
using QMS_System.Services;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.TransferTicket;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TicketTransferController : ControllerBase
    {
        private readonly ITicketTransferSvc _ticketTransferSvc;

        public TicketTransferController(ITicketTransferSvc ticketTransferSvc)
        {
            _ticketTransferSvc = ticketTransferSvc;
        }

        [HttpPost]
        [Authorize(Policy = Permissions.TicketTransferPermission.Transfer)]
        public async Task<IActionResult> Transfer([FromBody] TransferTicketRequest request)
        {
            var data = await _ticketTransferSvc.TransferAsync(User.GetAccountId(), request);
            return Ok(ApiResponse<List<TicketTransferResponse>>.Ok(data, "Đã gửi yêu cầu chuyển quầy"));
        }

        [HttpGet("incoming")]
        [Authorize(Policy = Permissions.TicketTransferPermission.View)]
        public async Task<IActionResult> GetIncoming()
        {
            var data = await _ticketTransferSvc.GetIncomingAsync(User.GetAccountId());
            return Ok(ApiResponse<List<TicketTransferResponse>>.Ok(data));
        }

        [HttpPost("accept")]
        [Authorize(Policy = Permissions.TicketTransferPermission.Respond)]
        public async Task<IActionResult> Accept([FromBody] AcceptTransferRequest request)
        {
            var data = await _ticketTransferSvc.AcceptAsync(User.GetAccountId(), request);
            return Ok(ApiResponse<List<TicketTransferResponse>>.Ok(data, "Đã tiếp nhận"));
        }

        [HttpPost("reject")]
        [Authorize(Policy = Permissions.TicketTransferPermission.Respond)]
        public async Task<IActionResult> Reject([FromBody] RejectTransferRequest request)
        {
            var data = await _ticketTransferSvc.RejectAsync(User.GetAccountId(), request);
            return Ok(ApiResponse<List<TicketTransferResponse>>.Ok(data, "Đã từ chối, phiếu được trả về quầy yêu cầu"));
        }
    }
}