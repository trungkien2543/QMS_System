using QMS_System.Models;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationRecipientResponse
    {
        public long Id { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = default!;
        public string? CustomerEmail { get; set; }
        public NotificationRecipientStatus Status { get; set; }
        public DateTimeOffset? SentAt { get; set; }
        public DateTimeOffset? ReadAt { get; set; }
        public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; }
        public DateTimeOffset? LastAttemptAt { get; set; }
    }
}
