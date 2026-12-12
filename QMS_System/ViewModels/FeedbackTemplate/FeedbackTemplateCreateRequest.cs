using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.FeedbackTemplate
{
    public class FeedbackTemplateCreateRequest
    {
        [Required(ErrorMessage = "Mã mẫu đánh giá không được để trống")]
        [StringLength(256, ErrorMessage = "Mã mẫu đánh giá tối đa 256 ký tự")]
        [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Mã mẫu đánh giá chỉ gồm chữ và số")]
        public string Code { get; set; } = default!;

        [Required(ErrorMessage = "Tên mẫu đánh giá không được để trống")]
        [StringLength(256, ErrorMessage = "Tên mẫu đánh giá tối đa 256 ký tự")]
        public string Name { get; set; } = default!;

        // Thứ tự trong danh sách chính là số thứ tự câu hỏi
        [Required(ErrorMessage = "Mẫu đánh giá phải có câu hỏi")]
        public List<FeedbackQuestionRequest> Questions { get; set; } = new();
    }
}
