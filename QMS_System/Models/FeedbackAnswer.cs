using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class FeedbackAnswer
    {
        public long Id { get; set; }

        public long TicketFeedbackId { get; set; }
        public TicketFeedback TicketFeedback { get; set; } = default!;

        // Bản chụp câu hỏi tại thời điểm khách đánh giá
        public int Order { get; set; }

        public FeedbackQuestionType QuestionType { get; set; }

        [Required]
        [StringLength(500)]
        public string QuestionContent { get; set; } = default!;

        // Câu trả lời, chỉ có 1 trong 3 tùy loại câu
        // MultipleChoice: nội dung option khách chọn
        [StringLength(500)]
        public string? SelectedOption { get; set; }

        // TextInput: nội dung khách nhập
        [StringLength(4000)]
        public string? TextValue { get; set; }

        // StarRating: số sao khách chọn và số sao tối đa của câu
        [Range(1, 5)]
        public byte? StarValue { get; set; }

        [Range(1, 5)]
        public byte? MaxStars { get; set; }
    }
}
