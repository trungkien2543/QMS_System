using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum NotificationChannel
    {
        InApp = 0,   // Notification System
        Email = 1
    }

    public enum NotificationSendMode
    {
        Immediate = 0,   // Ngay lập tức
        Scheduled = 1    // Tùy chọn
    }

    public enum NotificationRecipientStatus
    {
        Pending = 0,   // chờ gửi
        Success = 1,   // thành công
        Failed = 2     // thất bại
    }

    public class Notification
    {
        public long Id { get; set; }

        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(255)]
        public string Title { get; set; } = default!;

        [StringLength(255)]
        public string? Program { get; set; }

        [Required(ErrorMessage = "Nội dung không được để trống")]
        [StringLength(2000)]
        public string Body { get; set; } = default!;

        public NotificationChannel Channel { get; set; } = NotificationChannel.InApp;

        public NotificationSendMode SendMode { get; set; } = NotificationSendMode.Immediate;

        // Thời điểm gửi (UTC); Ngay lập tức = thời điểm tạo
        public DateTimeOffset SendAt { get; set; }

        // Múi giờ hiển thị thời gian gửi (mặc định theo đơn vị)
        [Required]
        [StringLength(100)]
        public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";

        public DateTimeOffset CreatedAt { get; set; }

        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        public int? CreatedByAccountId { get; set; }        // null = hệ thống tự sinh
        public Account? CreatedByAccount { get; set; }

        public ICollection<NotificationRecipient> Recipients { get; set; } = new List<NotificationRecipient>();

        public ICollection<NotificationAttachment> Attachments { get; set; } = new List<NotificationAttachment>();
    }
}