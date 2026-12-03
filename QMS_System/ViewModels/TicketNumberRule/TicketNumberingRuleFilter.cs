using QMS_System.Models;

namespace QMS_System.ViewModels.TicketNumberRule
{
    public class TicketNumberingRuleFilter
    {
        public NumberingScope? Scope { get; set; }
        public NumberingCodeSource? CodeSource { get; set; }

        // Tìm chứa chuỗi trên mã nhập tay, mã dịch vụ, tên dịch vụ
        public string? Keyword { get; set; }
    }
}
