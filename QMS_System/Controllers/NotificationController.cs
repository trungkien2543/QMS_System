using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Constants;
using QMS_System.Helpers.Extensions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Notification;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationSvc _notificationSvc;

        public NotificationController(INotificationSvc notificationSvc)
        {
            _notificationSvc = notificationSvc;
        }

        [HttpPost("validate-info")]
        [Authorize(Policy = Permissions.NotificationPermission.Create)]
        public IActionResult ValidateInfo([FromBody] NotificationInfoValidateRequest request)
        {
            var result = _notificationSvc.ValidateInfo(request);
            return Ok(ApiResponse<NotificationInfoValidateResponse>.Ok(result, "Thông tin hợp lệ"));
        }

        [HttpGet("recipients")]
        [Authorize(Policy = Permissions.NotificationPermission.Create)]
        [Authorize(Policy = Permissions.CustomerPermission.View)]
        public async Task<IActionResult> GetCandidates(
            [FromQuery] PagingRequest paging, [FromQuery] NotificationCandidateFilter filter)
        {
            var result = await _notificationSvc.GetCandidatesAsync(User.GetUnitCode(), paging, filter);
            return Ok(ApiResponse<PagedResponse<NotificationCandidateResponse>>.Ok(result));
        }

        [HttpPost("preview")]
        [Authorize(Policy = Permissions.NotificationPermission.Create)]
        public async Task<IActionResult> Preview([FromBody] NotificationPreviewRequest request)
        {
            var result = await _notificationSvc.PreviewAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<NotificationPreviewResponse>.Ok(result));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.NotificationPermission.Create)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Create([FromForm] NotificationCreateRequest request)
        {
            var result = await _notificationSvc.CreateAsync(User.GetUnitCode(), User.GetAccountId(), request);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<NotificationCreateResponse>.Ok(
                    result, $"Đã tạo thông báo cho {result.ReceiverCount} người nhận", StatusCodes.Status201Created));
        }

        [HttpGet]
        [Authorize(Policy = Permissions.NotificationPermission.View)]
        public async Task<IActionResult> GetList(
            [FromQuery] PagingRequest paging, [FromQuery] NotificationFilter filter)
        {
            var result = await _notificationSvc.GetListAsync(User.GetUnitCode(), paging, filter);
            return Ok(ApiResponse<PagedResponse<NotificationListItemResponse>>.Ok(result));
        }

        [HttpGet("{id:long}")]
        [Authorize(Policy = Permissions.NotificationPermission.View)]
        public async Task<IActionResult> GetById(long id)
        {
            var result = await _notificationSvc.GetByIdAsync(User.GetUnitCode(), id);
            return Ok(ApiResponse<NotificationDetailResponse>.Ok(result));
        }

        [HttpGet("{id:long}/recipients")]
        [Authorize(Policy = Permissions.NotificationPermission.View)]
        public async Task<IActionResult> GetRecipients(
            long id, [FromQuery] PagingRequest paging, [FromQuery] NotificationRecipientFilter filter)
        {
            var result = await _notificationSvc.GetRecipientsAsync(User.GetUnitCode(), id, paging, filter);
            return Ok(ApiResponse<PagedResponse<NotificationRecipientResponse>>.Ok(result));
        }

        [HttpPost("{id:long}/retry")]
        [Authorize(Policy = Permissions.NotificationPermission.Retry)]
        public async Task<IActionResult> Retry(long id, [FromBody] NotificationRetryRequest request)
        {
            var result = await _notificationSvc.RetryAsync(User.GetUnitCode(), id, request);
            return Ok(ApiResponse<NotificationRetryResponse>.Ok(
                result, $"Đã đưa {result.RequeuedCount} người nhận vào hàng đợi gửi lại"));
        }

        [HttpGet("me")]
        public async Task<IActionResult> GetMyList(
            [FromQuery] PagingRequest paging, [FromQuery] NotificationAppFilter filter)
        {
            var result = await _notificationSvc.GetMyListAsync(User.GetAccountId(), paging, filter);
            return Ok(ApiResponse<PagedResponse<NotificationAppResponse>>.Ok(result));
        }

        [HttpGet("me/unread-count")]
        public async Task<IActionResult> GetMyUnreadCount()
        {
            var result = await _notificationSvc.GetMyUnreadCountAsync(User.GetAccountId());
            return Ok(ApiResponse<NotificationUnreadCountResponse>.Ok(result));
        }

        [HttpGet("me/{id:long}")]
        public async Task<IActionResult> GetMyById(long id)
        {
            var result = await _notificationSvc.GetMyByIdAsync(User.GetAccountId(), id);
            return Ok(ApiResponse<NotificationAppDetailResponse>.Ok(result));
        }

        [HttpPost("me/{id:long}/read")]
        public async Task<IActionResult> MarkRead(long id)
        {
            var result = await _notificationSvc.MarkReadAsync(User.GetAccountId(), id);
            return Ok(ApiResponse<NotificationAppResponse>.Ok(result, "Đã đánh dấu đã đọc"));
        }

        [HttpPost("me/read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            var result = await _notificationSvc.MarkAllReadAsync(User.GetAccountId());
            return Ok(ApiResponse<NotificationReadAllResponse>.Ok(result, "Đã đánh dấu tất cả đã đọc"));
        }
    }
}