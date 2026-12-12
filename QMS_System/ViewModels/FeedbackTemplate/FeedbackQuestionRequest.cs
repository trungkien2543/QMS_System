using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.FeedbackTemplate
{
    public class FeedbackQuestionRequest
    {
        public FeedbackQuestionType Type { get; set; }

        [Required(ErrorMessage = "Nội dung câu hỏi không được để trống")]
        [StringLength(500, ErrorMessage = "Nội dung câu hỏi tối đa 500 ký tự")]
        public string Content { get; set; } = default!;

        public bool IsRequired { get; set; }

        // MultipleChoice: danh sách nội dung option theo thứ tự hiển thị (tối thiểu 2)
        public List<string>? Options { get; set; }

        // TextInput: giới hạn ký tự khách được nhập
        public int? MaxLength { get; set; }

        // StarRating: số sao (1..5)
        public int? MaxStars { get; set; }
    }
}
