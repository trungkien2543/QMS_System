using QMS_System.Models;

namespace QMS_System.ViewModels.TicketNumberRule
{
    public class PreviewTicketNumberingResponse
    {
        public string ServiceCode { get; set; } = default!;

        // Quy tắc đang áp dụng cho dịch vụ: System = chung, Service = riêng
        public NumberingScope Scope { get; set; }

        // Số kế tiếp nếu bốc số ngay lúc này, ví dụ "ABC00028"
        public string Number { get; set; } = default!;
    }
}
