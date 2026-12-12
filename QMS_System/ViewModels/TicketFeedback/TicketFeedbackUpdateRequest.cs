using QMS_System.ViewModels.Feedback;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.TicketFeedback
{
    public class TicketFeedbackUpdateRequest
    {
        [RegularExpression(@"^\d{0,10}$", ErrorMessage = "Số điện thoại chỉ gồm số, tối đa 10 ký tự")]
        public string? CustomerPhone { get; set; }

        [RegularExpression(@"^[\p{L}\p{N} ]{0,50}$", ErrorMessage = "Họ và tên chỉ gồm chữ và số, tối đa 50 ký tự")]
        public string? CustomerName { get; set; }

        [StringLength(256, ErrorMessage = "Ý kiến khác tối đa 256 ký tự")]
        public string? OtherComment { get; set; }

        [Required(ErrorMessage = "Vui lòng trả lời câu hỏi")]
        public List<FeedbackAnswerRequest> Answers { get; set; } = new();
    }
}
