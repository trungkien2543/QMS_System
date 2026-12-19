using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class NotificationRecipient
    {
        public long Id { get; set; }

        public long NotificationId { get; set; }
        public Notification Notification { get; set; } = default!;

        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = default!;

        public NotificationRecipientStatus Status { get; set; } = NotificationRecipientStatus.Pending;

        public DateTimeOffset? SentAt { get; set; }

        // Dùng cho kênh Notification System: null = chưa đọc
        public DateTimeOffset? ReadAt { get; set; }

        [StringLength(500)]
        public string? ErrorMessage { get; set; }

        public int RetryCount { get; set; }

        public DateTimeOffset? LastAttemptAt { get; set; }
    }
}
