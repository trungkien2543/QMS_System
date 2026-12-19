using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Notification
{
    public class NotificationInfoRequest
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(255, ErrorMessage = "Tiêu đề tối đa 255 ký tự")]
        public string Title { get; set; } = default!;

        [StringLength(255, ErrorMessage = "Chương trình tối đa 255 ký tự")]
        public string? Program { get; set; }

        [Required(ErrorMessage = "Nội dung không được để trống")]
        [StringLength(2000, ErrorMessage = "Nội dung tối đa 2000 ký tự")]
        public string Body { get; set; } = default!;

        [Required(ErrorMessage = "Chưa chọn hình thức gửi")]
        [EnumDataType(typeof(NotificationChannel), ErrorMessage = "Hình thức gửi không hợp lệ")]
        public NotificationChannel? Channel { get; set; }

        [EnumDataType(typeof(NotificationSendMode), ErrorMessage = "Kiểu thời gian gửi không hợp lệ")]
        public NotificationSendMode SendMode { get; set; } = NotificationSendMode.Immediate;

        // Bắt buộc khi SendMode = Scheduled
        public DateTimeOffset? ScheduledAt { get; set; }

        // Không gửi thì dùng múi giờ mặc định của đơn vị
        public string? TimeZoneId { get; set; }
    }
}
