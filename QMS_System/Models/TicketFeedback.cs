using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class TicketFeedback
    {
        public long Id { get; set; }

        // Bản chụp mẫu tại thời điểm khách đánh giá (không khóa ngoại)
        [Required]
        [StringLength(256)]
        public string TemplateCode { get; set; } = default!;

        [Required]
        [StringLength(256)]
        public string TemplateName { get; set; } = default!;

        public DateTimeOffset CreatedAt { get; set; }

        // Khóa ngoại
        public long TicketHandlingId { get; set; }
        public TicketHandling TicketHandling { get; set; } = default!;

        public ICollection<FeedbackAnswer> Answers { get; set; } = new List<FeedbackAnswer>();
    }
}