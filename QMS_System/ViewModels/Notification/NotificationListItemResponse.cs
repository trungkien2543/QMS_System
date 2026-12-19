using QMS_System.Models;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationListItemResponse
    {
        public long Id { get; set; }
        public string Title { get; set; } = default!;
        public string? Program { get; set; }
        public NotificationChannel Channel { get; set; }
        public NotificationSendMode SendMode { get; set; }
        public DateTimeOffset SendAt { get; set; }
        public string TimeZoneId { get; set; } = default!;
        public DateTimeOffset CreatedAt { get; set; }
        public int? CreatedByAccountId { get; set; }
        public string? CreatedByName { get; set; }
        public int TotalRecipients { get; set; }
        public int PendingCount { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
        public int AttachmentCount { get; set; }
    }
}
