using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum FeedbackQuestionType
    {
        MultipleChoice = 0,
        TextInput = 1,
        StarRating = 2
    }

    public class FeedbackQuestion
    {
        public long Id { get; set; }

        [Required]
        [StringLength(256)]
        public string TemplateCode { get; set; } = default!;
        public FeedbackTemplate Template { get; set; } = default!;

        // Số thứ tự hiển thị, bắt đầu từ 1, được reset theo vị trí trong danh sách khi lưu
        public int Order { get; set; }

        public FeedbackQuestionType Type { get; set; }

        [Required]
        [StringLength(500)]
        public string Content { get; set; } = default!;

        // Bắt buộc: khách phải nhập mới gửi được
        public bool IsRequired { get; set; }

        // Chỉ dùng cho TextInput
        public int? MaxLength { get; set; }

        // Chỉ dùng cho StarRating (1..5)
        public int? MaxStars { get; set; }

        // Chỉ dùng cho MultipleChoice
        public ICollection<FeedbackQuestionOption> Options { get; set; } = new List<FeedbackQuestionOption>();
    }

    public class FeedbackQuestionOption
    {
        public long Id { get; set; }

        public long QuestionId { get; set; }
        public FeedbackQuestion Question { get; set; } = default!;

        public int Order { get; set; }

        [Required]
        [StringLength(500)]
        public string Content { get; set; } = default!;
    }
}
