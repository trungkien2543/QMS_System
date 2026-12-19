
using Microsoft.EntityFrameworkCore;
using QMS_System.Helpers;
using QMS_System.Models;
using SendEmail.Helpers;

namespace QMS_System.Workers
{
    public class NotificationDispatcher : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);
        private const int BatchSize = 100;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationDispatcher> _logger;

        public NotificationDispatcher(
            IServiceScopeFactory scopeFactory,
            ILogger<NotificationDispatcher> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await DispatchAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Lỗi khi gửi thông báo");
                }

                try
                {
                    await Task.Delay(Interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task DispatchAsync()
        {
            using var scope = _scopeFactory.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<MyDBContext>();
            var mailHelper = scope.ServiceProvider.GetRequiredService<SendMailHepler>();

            // Lấy cấu hình email
            var emailConfig = scope.ServiceProvider.GetRequiredService<IConfiguration>()
                .GetSection("EmailConfig");

            var smtpServer = emailConfig["SmtpServer"];
            var sender = emailConfig["Sender"];
            var password = emailConfig["Password"];
            var portNum = int.Parse(emailConfig["Port"] ?? "587");

            while (true)
            {
                var now = DateTimeOffset.UtcNow;

                var batch = await db.NotificationRecipients
                    .Include(r => r.Notification)
                    .Include(r => r.Customer)
                    .Where(r =>
                        r.Status == NotificationRecipientStatus.Pending &&
                        r.Notification.SendAt <= now)
                    .OrderBy(r => r.Id)
                    .Take(BatchSize)
                    .ToListAsync();

                if (batch.Count == 0)
                    return;

                var attachmentCache = new Dictionary<long, List<AttachmentData>>();

                foreach (var recipient in batch)
                {
                    var attemptAt = DateTimeOffset.UtcNow;
                    recipient.LastAttemptAt = attemptAt;

                    try
                    {
                        if (recipient.Notification.Channel == NotificationChannel.Email)
                        {
                            // Lấy attachment từ cache hoặc database
                            if (!attachmentCache.TryGetValue(
                                recipient.NotificationId, out var files))
                            {
                                files = await db.NotificationAttachments
                                    .AsNoTracking()
                                    .Where(a => a.NotificationId == recipient.NotificationId)
                                    .Select(a => new AttachmentData(
                                        a.FileName,
                                        a.ContentType,
                                        a.Data))
                                    .ToListAsync();

                                attachmentCache[recipient.NotificationId] = files;
                            }

                            // Helper hiện tại chỉ hỗ trợ một file đính kèm
                            var result = mailHelper.SendEMailWithMailKit(
                                new List<string> { recipient.Customer.Email },
                                recipient.Notification.Title,
                                smtpServer!,
                                sender!,
                                recipient.Notification.Body,
                                password!,
                                "",
                                "",
                                portNum,
                                "",
                                "",
                                files.FirstOrDefault()?.Data
                            );

                            // Helper trả về thông báo lỗi dạng string
                            if (result != "Mails send successfully to all clients")
                                throw new Exception(result);
                        }

                        recipient.Status = NotificationRecipientStatus.Success;
                        recipient.SentAt = DateTimeOffset.UtcNow;
                        recipient.ErrorMessage = null;
                    }
                    catch (Exception ex)
                    {
                        recipient.Status = NotificationRecipientStatus.Failed;

                        recipient.ErrorMessage = ex.Message.Length > 500
                            ? ex.Message[..500]
                            : ex.Message;

                        _logger.LogWarning(
                            ex,
                            "Gửi thông báo {NotificationId} cho khách {CustomerId} thất bại",
                            recipient.NotificationId,
                            recipient.CustomerId);
                    }

                    // Lưu trạng thái từng recipient
                    await db.SaveChangesAsync();
                }

                db.ChangeTracker.Clear();
            }
        }
    }
}
