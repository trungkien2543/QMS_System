using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.FeedbackTemplate
{
    public class FeedbackTemplateUpdateRequest
    {
        [Required(ErrorMessage = "Tên mẫu đánh giá không được để trống")]
        [StringLength(256, ErrorMessage = "Tên mẫu đánh giá tối đa 256 ký tự")]
        public string Name { get; set; } = default!;

        [Required(ErrorMessage = "Mẫu đánh giá phải có câu hỏi")]
        public List<FeedbackQuestionRequest> Questions { get; set; } = new();
    }
}
