using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.FeedbackSetting
{
    public class FeedbackSettingUpdateRequest
    {
        [Required(ErrorMessage = "Vui lòng chọn mẫu đánh giá")]
        public string TemplateCode { get; set; } = default!;
    }
}
