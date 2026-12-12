using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class TicketFeedback
    {
        public long Id { get; set; }

        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        // STT khách nhập, có thể chưa tồn tại trong hệ thống
        [Required]
        [StringLength(50)]
        public string TicketNumber { get; set; } = default!;

        // Ngày sử dụng dịch vụ: 00:00 giờ Việt Nam, lưu dạng UTC
        public DateTimeOffset ServiceDate { get; set; }

        // Quầy được đánh giá
        [Required]
        [StringLength(50)]
        public string CounterCode { get; set; } = default!;
        public Counter Counter { get; set; } = default!;

        // Bản chụp mẫu tại thời điểm khách đánh giá (không khóa ngoại)
        [Required]
        [StringLength(256)]
        public string TemplateCode { get; set; } = default!;

        [Required]
        [StringLength(256)]
        public string TemplateName { get; set; } = default!;

        // Ba trường không bắt buộc
        [StringLength(10)]
        [RegularExpression(@"^\d{1,10}$", ErrorMessage = "Số điện thoại chỉ gồm số, tối đa 10 ký tự")]
        public string? CustomerPhone { get; set; }

        [StringLength(50)]
        [RegularExpression(@"^[\p{L}\p{N} ]+$", ErrorMessage = "Họ và tên chỉ gồm chữ và số")]
        public string? CustomerName { get; set; }

        [StringLength(256)]
        public string? OtherComment { get; set; }

        // Thời gian đánh giá
        public DateTimeOffset CreatedAt { get; set; }

        // Lượt phục vụ của STT nếu STT tồn tại và đã được xử lý
        public long? TicketHandlingId { get; set; }
        public TicketHandling? TicketHandling { get; set; }

        public ICollection<FeedbackAnswer> Answers { get; set; } = new List<FeedbackAnswer>();
    }
}