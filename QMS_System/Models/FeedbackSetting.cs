namespace QMS_System.Models
{
    // Thiết lập hiển thị đánh giá của từng đơn vị: mỗi đơn vị 1 dòng
    public class FeedbackSetting
    {
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        public string? TemplateCode { get; set; }
        public FeedbackTemplate? Template { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
    }
}