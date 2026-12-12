using QMS_System.Models;

namespace QMS_System.ViewModels.Feedback
{
    public class TicketFeedbackResponse
    {
        public long Id { get; set; }

        // STT đánh giá
        public string TicketNumber { get; set; } = default!;

        public DateTimeOffset ServiceDate { get; set; }

        // Quầy dịch vụ
        public string CounterCode { get; set; } = default!;
        public string CounterName { get; set; } = default!;

        public string TemplateCode { get; set; } = default!;
        public string TemplateName { get; set; } = default!;

        // Thời gian đánh giá
        public DateTimeOffset CreatedAt { get; set; }

        // Nội dung: các tiêu chí đánh giá nối bằng " / ",
        // ví dụ "Thời gian xử lý: Tệ / Thái độ nhân viên: Bình thường / Mức độ hài lòng: 4/5 sao"
        public string Content { get; set; } = string.Empty;

        // Ý kiến khác
        public string? OtherComment { get; set; }

        public string? CustomerPhone { get; set; }
        public string? CustomerName { get; set; }

        public List<FeedbackAnswerResponse> Answers { get; set; } = new();
    }

    public class FeedbackAnswerResponse
    {
        public long Id { get; set; }
        public int Order { get; set; }
        public FeedbackQuestionType QuestionType { get; set; }
        public string QuestionContent { get; set; } = default!;
        public string? SelectedOption { get; set; }
        public string? TextValue { get; set; }
        public byte? StarValue { get; set; }
        public byte? MaxStars { get; set; }
    }
}
