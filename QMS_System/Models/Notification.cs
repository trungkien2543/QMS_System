using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum NotificationChannel
    {
        InApp = 0,
        Email = 1
    }

    public enum NotificationStatus
    {
        Pending = 0,   // chờ gửi
        Sent = 1,      // đã gửi
        Failed = 2,    // gửi thất bại
        Read = 3       // khách đã đọc
    }

    public class Notification
    {
        public long Id { get; set; }

        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(255)]
        public string Title { get; set; } = default!;

        [Required(ErrorMessage = "Nội dung không được để trống")]
        [StringLength(2000)]
        public string Body { get; set; } = default!;

        public NotificationChannel Channel { get; set; } = NotificationChannel.InApp;

        public NotificationStatus Status { get; set; } = NotificationStatus.Pending;

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? SentAt { get; set; }
        public DateTimeOffset? ReadAt { get; set; }

        // Khóa ngoại
        public int CustomerId { get; set; }                 // người nhận
        public Customer Customer { get; set; } = default!;

        public int? CreatedByAccountId { get; set; }        // null = hệ thống tự sinh
        public Account? CreatedByAccount { get; set; }
    }
}