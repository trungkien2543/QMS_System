using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Feedback
{
    public class TicketFeedbackLookupRequest
    {
        [Required(ErrorMessage = "STT không được để trống")]
        [StringLength(50, ErrorMessage = "STT tối đa 50 ký tự")]
        public string TicketNumber { get; set; } = default!;

        // Ngày sử dụng dịch vụ; không gửi thì lấy hôm nay
        public DateTimeOffset? ServiceDate { get; set; }
    }
}
