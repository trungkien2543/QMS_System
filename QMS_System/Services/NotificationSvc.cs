using System.ComponentModel.DataAnnotations;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using QMS_System.Constants;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Helpers.Extensions;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Notification;

namespace QMS_System.Services
{
    public class NotificationSvc : INotificationSvc
    {
        private sealed record ResolvedInfo(
            string Title, string? Program, string Body,
            NotificationChannel Channel, NotificationSendMode SendMode,
            DateTimeOffset SendAt, string TimeZoneId);

        private readonly MyDBContext _db;
        private readonly IMapper _mapper;

        public NotificationSvc(MyDBContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }

        // ===== Tạo thông báo =====

        public NotificationInfoValidateResponse ValidateInfo(NotificationInfoValidateRequest request)
        {
            var info = ResolveInfo(request);

            var files = request.FileInfos ?? new List<NotificationFileInfoRequest>();
            if (files.Count > AttachmentHelper.MaxFiles)
                throw new BadRequestException($"Tối đa {AttachmentHelper.MaxFiles} tệp đính kèm");

            foreach (var file in files)
                AttachmentHelper.GetContentType(file.FileName, file.Size);

            return new NotificationInfoValidateResponse
            {
                SendAt = info.SendAt,
                SendAtLocal = TimeZoneHelper.ToLocal(info.SendAt, info.TimeZoneId),
                TimeZoneId = info.TimeZoneId
            };
        }

        public async Task<PagedResponse<NotificationCandidateResponse>> GetCandidatesAsync(
            string unitCode, PagingRequest paging, NotificationCandidateFilter filter)
        {
            var query = UnitCustomers(unitCode);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                var hasId = int.TryParse(keyword, out var customerId);

                query = query.Where(c =>
                    (hasId && c.Id == customerId)
                    || c.Name.ToLower().Contains(keyword)
                    || c.Email.ToLower().Contains(keyword));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(c => c.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<NotificationCandidateResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            foreach (var item in items)
            {
                item.InvalidReason = GetInvalidReason(filter.Channel, item.Email, item.AccountActive);
                item.IsValid = item.InvalidReason is null;
            }

            return new PagedResponse<NotificationCandidateResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = total
            };
        }

        public async Task<NotificationPreviewResponse> PreviewAsync(string unitCode, NotificationPreviewRequest request)
        {
            var info = ResolveInfo(request);
            var (valid, invalid) = await EvaluateRecipientsAsync(unitCode, info.Channel, request.CustomerIds);

            return new NotificationPreviewResponse
            {
                ValidCount = valid.Count,
                InvalidCount = invalid.Count,
                CanSend = valid.Count > 0,
                SendAt = info.SendAt,
                SendAtLocal = TimeZoneHelper.ToLocal(info.SendAt, info.TimeZoneId),
                TimeZoneId = info.TimeZoneId,
                InvalidRecipients = invalid.Take(50).ToList()
            };
        }

        public async Task<NotificationCreateResponse> CreateAsync(
            string unitCode, int accountId, NotificationCreateRequest request)
        {
            var info = ResolveInfo(request);
            var (valid, invalid) = await EvaluateRecipientsAsync(unitCode, info.Channel, request.CustomerIds);

            if (valid.Count == 0)
                throw new BadRequestException("Cần ít nhất một người nhận hợp lệ");

            var attachments = await AttachmentHelper.ReadAsync(request.Files);
            var now = DateTimeOffset.UtcNow;

            var notification = new Notification
            {
                Title = info.Title,
                Program = info.Program,
                Body = info.Body,
                Channel = info.Channel,
                SendMode = info.SendMode,
                SendAt = info.SendAt,
                TimeZoneId = info.TimeZoneId,
                CreatedAt = now,
                UnitCode = unitCode,
                CreatedByAccountId = accountId,
                Recipients = valid.Select(customerId => new NotificationRecipient
                {
                    CustomerId = customerId,
                    Status = NotificationRecipientStatus.Pending
                }).ToList(),
                Attachments = attachments.Select(a => new NotificationAttachment
                {
                    FileName = a.FileName,
                    ContentType = a.ContentType,
                    Size = a.Data.Length,
                    Data = a.Data,
                    CreatedAt = now
                }).ToList()
            };

            _db.Notifications.Add(notification);
            await _db.SaveChangesSafeAsync();

            return new NotificationCreateResponse
            {
                Id = notification.Id,
                ReceiverCount = valid.Count,
                SkippedCount = invalid.Count,
                SendAt = info.SendAt,
                SendAtLocal = TimeZoneHelper.ToLocal(info.SendAt, info.TimeZoneId),
                TimeZoneId = info.TimeZoneId
            };
        }

        // ===== Quản trị =====

        public async Task<PagedResponse<NotificationListItemResponse>> GetListAsync(
            string unitCode, PagingRequest paging, NotificationFilter filter)
        {
            var query = _db.Notifications.AsNoTracking().Where(n => n.UnitCode == unitCode);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                query = query.Where(n => n.Title.ToLower().Contains(keyword)
                    || (n.Program != null && n.Program.ToLower().Contains(keyword)));
            }

            if (filter.Channel.HasValue)
                query = query.Where(n => n.Channel == filter.Channel.Value);

            if (filter.SendMode.HasValue)
                query = query.Where(n => n.SendMode == filter.SendMode.Value);

            if (filter.From.HasValue)
            {
                var from = filter.From.Value.ToUniversalTime();
                query = query.Where(n => n.CreatedAt >= from);
            }

            if (filter.To.HasValue)
            {
                var to = filter.To.Value.ToUniversalTime();
                query = query.Where(n => n.CreatedAt <= to);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<NotificationListItemResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<NotificationListItemResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = total
            };
        }

        public async Task<NotificationDetailResponse> GetByIdAsync(string unitCode, long id)
        {
            var result = await _db.Notifications
                .AsNoTracking()
                .Where(n => n.Id == id && n.UnitCode == unitCode)
                .ProjectTo<NotificationDetailResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy thông báo");

            result.SendAtLocal = TimeZoneHelper.ToLocal(result.SendAt, result.TimeZoneId);
            await FillDataUrlAsync(result.Id, result.Attachments);
            return result;
        }

        public async Task<PagedResponse<NotificationRecipientResponse>> GetRecipientsAsync(
            string unitCode, long id, PagingRequest paging, NotificationRecipientFilter filter)
        {
            await EnsureNotificationExistsAsync(unitCode, id);

            var query = _db.NotificationRecipients.AsNoTracking().Where(r => r.NotificationId == id);

            if (filter.Status.HasValue)
                query = query.Where(r => r.Status == filter.Status.Value);

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var keyword = filter.Keyword.Trim().ToLower();
                var hasId = int.TryParse(keyword, out var customerId);

                query = query.Where(r =>
                    (hasId && r.CustomerId == customerId)
                    || r.Customer.Name.ToLower().Contains(keyword)
                    || r.Customer.Email.ToLower().Contains(keyword));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(r => r.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<NotificationRecipientResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<NotificationRecipientResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = total
            };
        }

        // Thử lại có kiểm soát: chỉ người nhận thất bại, tối đa MaxRetry lần, cách nhau tối thiểu RetryCooldownSeconds
        public async Task<NotificationRetryResponse> RetryAsync(string unitCode, long id, NotificationRetryRequest request)
        {
            await EnsureNotificationExistsAsync(unitCode, id);

            var query = _db.NotificationRecipients
                .Where(r => r.NotificationId == id && r.Status == NotificationRecipientStatus.Failed);

            var recipientIds = request.RecipientIds?.Distinct().ToList();
            if (recipientIds is { Count: > 0 })
                query = query.Where(r => recipientIds.Contains(r.Id));

            var failed = await query.ToListAsync();

            if (failed.Count == 0)
                throw new BadRequestException("Không có người nhận thất bại để thử lại");

            var cooldownLimit = DateTimeOffset.UtcNow.AddSeconds(-NotificationRules.RetryCooldownSeconds);

            var eligible = failed
                .Where(r => r.RetryCount < NotificationRules.MaxRetry
                            && (r.LastAttemptAt is null || r.LastAttemptAt <= cooldownLimit))
                .ToList();

            if (eligible.Count == 0)
                throw new BadRequestException(
                    $"Không có người nhận nào đủ điều kiện thử lại (tối đa {NotificationRules.MaxRetry} lần, "
                    + $"cách nhau tối thiểu {NotificationRules.RetryCooldownSeconds} giây)");

            foreach (var recipient in eligible)
            {
                recipient.Status = NotificationRecipientStatus.Pending;
                recipient.RetryCount++;
                recipient.ErrorMessage = null;
            }

            await _db.SaveChangesSafeAsync();

            return new NotificationRetryResponse
            {
                RequeuedCount = eligible.Count,
                SkippedCount = failed.Count - eligible.Count
            };
        }

        // ===== App khách hàng =====

        public async Task<PagedResponse<NotificationAppResponse>> GetMyListAsync(
            int customerId, PagingRequest paging, NotificationAppFilter filter)
        {
            var query = MyVisibleQuery(customerId).AsNoTracking();

            if (filter.UnreadOnly)
                query = query.Where(r => r.ReadAt == null);

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(r => r.SentAt)
                .ThenByDescending(r => r.Id)
                .Skip(paging.Skip)
                .Take(paging.PageSize)
                .ProjectTo<NotificationAppResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            return new PagedResponse<NotificationAppResponse>
            {
                Items = items,
                Page = paging.Page,
                PageSize = paging.PageSize,
                TotalItems = total
            };
        }

        public async Task<NotificationAppDetailResponse> GetMyByIdAsync(int customerId, long id)
        {
            var result = await MyVisibleQuery(customerId)
                .AsNoTracking()
                .Where(r => r.Id == id)
                .ProjectTo<NotificationAppDetailResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy thông báo");

            await FillDataUrlAsync(result.NotificationId, result.Attachments);
            return result;
        }

        public async Task<NotificationUnreadCountResponse> GetMyUnreadCountAsync(int customerId)
        {
            var count = await MyVisibleQuery(customerId).CountAsync(r => r.ReadAt == null);
            return new NotificationUnreadCountResponse { Count = count };
        }

        public async Task<NotificationAppResponse> MarkReadAsync(int customerId, long id)
        {
            var recipient = await MyVisibleQuery(customerId).FirstOrDefaultAsync(r => r.Id == id)
                ?? throw new NotFoundException("Không tìm thấy thông báo");

            if (recipient.ReadAt is null)
            {
                recipient.ReadAt = DateTimeOffset.UtcNow;
                await _db.SaveChangesSafeAsync();
            }

            return await _db.NotificationRecipients
                .AsNoTracking()
                .Where(r => r.Id == id)
                .ProjectTo<NotificationAppResponse>(_mapper.ConfigurationProvider)
                .FirstAsync();
        }

        public async Task<NotificationReadAllResponse> MarkAllReadAsync(int customerId)
        {
            var now = DateTimeOffset.UtcNow;

            var count = await MyVisibleQuery(customerId)
                .Where(r => r.ReadAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ReadAt, now));

            return new NotificationReadAllResponse { UpdatedCount = count };
        }

        // ===== Nội bộ =====

        // Khách hàng thuộc phạm vi đơn vị: đã từng đặt lịch hẹn ở dịch vụ của đơn vị
        private IQueryable<Customer> UnitCustomers(string unitCode)
            => _db.Customers.AsNoTracking()
                .Where(c => _db.Bookings.Any(b => b.CustomerId == c.Id && b.Service.UnitCode == unitCode));

        // Thông báo trong App: kênh Notification System và đã gửi thành công
        private IQueryable<NotificationRecipient> MyVisibleQuery(int customerId)
            => _db.NotificationRecipients.Where(r =>
                r.CustomerId == customerId
                && r.Status == NotificationRecipientStatus.Success
                && r.Notification.Channel == NotificationChannel.InApp);

        private async Task EnsureNotificationExistsAsync(string unitCode, long id)
        {
            var exists = await _db.Notifications.AnyAsync(n => n.Id == id && n.UnitCode == unitCode);
            if (!exists)
                throw new NotFoundException("Không tìm thấy thông báo");
        }

        private static ResolvedInfo ResolveInfo(NotificationInfoRequest request)
        {
            var title = ContentSafetyHelper.Clean(request.Title, "Tiêu đề", 255);
            var program = ContentSafetyHelper.Clean(request.Program, "Chương trình", 255, required: false);
            var body = ContentSafetyHelper.Clean(request.Body, "Nội dung", 2000);

            var channel = request.Channel ?? throw new BadRequestException("Chưa chọn hình thức gửi");

            var timeZoneId = string.IsNullOrWhiteSpace(request.TimeZoneId)
                ? TimeZoneHelper.DefaultTimeZoneId
                : request.TimeZoneId.Trim();
            TimeZoneHelper.Resolve(timeZoneId);

            var now = DateTimeOffset.UtcNow;
            DateTimeOffset sendAt;

            if (request.SendMode == NotificationSendMode.Immediate)
            {
                sendAt = now;
            }
            else
            {
                if (request.ScheduledAt is null)
                    throw new BadRequestException("Chưa chọn thời gian gửi");

                sendAt = request.ScheduledAt.Value.ToUniversalTime();
                if (sendAt <= now)
                    throw new BadRequestException("Thời gian gửi phải ở trong tương lai");
            }

            return new ResolvedInfo(
                title,
                program.Length == 0 ? null : program,
                body,
                channel,
                request.SendMode,
                sendAt,
                timeZoneId);
        }

        private async Task<(List<int> Valid, List<NotificationInvalidRecipientResponse> Invalid)>
            EvaluateRecipientsAsync(string unitCode, NotificationChannel channel, List<int>? customerIds)
        {
            // Không thêm trùng khách trong một thông báo
            var ids = customerIds?.Distinct().ToList() ?? new List<int>();

            if (ids.Count == 0)
                throw new BadRequestException("Chưa chọn người nhận");

            if (ids.Count > NotificationRules.MaxReceivers)
                throw new BadRequestException($"Chỉ được chọn tối đa {NotificationRules.MaxReceivers} người nhận mỗi lần");

            var customers = await UnitCustomers(unitCode)
                .Where(c => ids.Contains(c.Id))
                .ProjectTo<NotificationCandidateResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            if (customers.Count != ids.Count)
                throw new NotFoundException("Có khách hàng không tồn tại hoặc không thuộc phạm vi đơn vị");

            var valid = new List<int>();
            var invalid = new List<NotificationInvalidRecipientResponse>();

            foreach (var customer in customers)
            {
                var reason = GetInvalidReason(channel, customer.Email, customer.AccountActive);

                if (reason is null)
                    valid.Add(customer.CustomerId);
                else
                    invalid.Add(new NotificationInvalidRecipientResponse
                    {
                        CustomerId = customer.CustomerId,
                        Name = customer.Name,
                        Reason = reason
                    });
            }

            return (valid, invalid);
        }

        // Email cần địa chỉ hợp lệ; Notification System cần tài khoản có kênh nhận
        private static string? GetInvalidReason(NotificationChannel channel, string? email, bool accountActive)
        {
            if (channel == NotificationChannel.Email)
            {
                return string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email)
                    ? "Địa chỉ email không hợp lệ"
                    : null;
            }

            return accountActive ? null : "Tài khoản không có kênh nhận thông báo";
        }

        private async Task FillDataUrlAsync(long notificationId, List<NotificationAttachmentResponse> attachments)
        {
            if (attachments.Count == 0) return;

            var files = await _db.NotificationAttachments
                .AsNoTracking()
                .Where(a => a.NotificationId == notificationId)
                .Select(a => new { a.Id, a.Data })
                .ToDictionaryAsync(a => a.Id, a => a.Data);

            foreach (var attachment in attachments)
            {
                if (files.TryGetValue(attachment.Id, out var data))
                    attachment.DataUrl = DataUrlHelper.ToDataUrl(data, attachment.ContentType)!;
            }
        }
    }
}
