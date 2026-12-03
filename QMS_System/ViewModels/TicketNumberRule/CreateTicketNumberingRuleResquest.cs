using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.TicketNumberRule
{
    public class CreateTicketNumberingRuleRequest
    {
        [EnumDataType(typeof(NumberingScope), ErrorMessage = "Loại quy tắc không hợp lệ")]
        public NumberingScope Scope { get; set; }

        // Bắt buộc khi Scope = Service, phải để trống khi Scope = System
        [StringLength(50)]
        public string? ServiceCode { get; set; }

        [EnumDataType(typeof(NumberingCodeSource), ErrorMessage = "Nguồn mã không hợp lệ")]
        public NumberingCodeSource CodeSource { get; set; }

        // Bắt buộc khi CodeSource = Manual
        [RegularExpression(@"^[A-Za-z0-9_-]{3}$", ErrorMessage = "Mã gồm đúng 3 ký tự: chữ, số, \"-\" hoặc \"_\"")]
        public string? ManualCode { get; set; }

        [EnumDataType(typeof(NumberingCodePosition), ErrorMessage = "Vị trí mã không hợp lệ")]
        public NumberingCodePosition CodePosition { get; set; }

        [Range(1, 99999, ErrorMessage = "Số bắt đầu từ 1 đến 99999")]
        public int StartNumber { get; set; } = 1;
    }
}
