using QMS_System.Models;

namespace QMS_System.ViewModels.FeedbackTemplate
{
    // Dùng chung cho danh sách và chi tiết
    public class FeedbackTemplateResponse
    {
        public string Code { get; set; } = default!;
        public string Name { get; set; } = default!;
        public int QuestionCount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
        public List<FeedbackQuestionResponse> Questions { get; set; } = new();
    }

    public class FeedbackQuestionResponse
    {
        public long Id { get; set; }
        public int Order { get; set; }
        public FeedbackQuestionType Type { get; set; }
        public string Content { get; set; } = default!;
        public bool IsRequired { get; set; }
        public int? MaxLength { get; set; }
        public int? MaxStars { get; set; }
        public List<FeedbackQuestionOptionResponse> Options { get; set; } = new();
    }

    public class FeedbackQuestionOptionResponse
    {
        public long Id { get; set; }
        public int Order { get; set; }
        public string Content { get; set; } = default!;
    }
}
