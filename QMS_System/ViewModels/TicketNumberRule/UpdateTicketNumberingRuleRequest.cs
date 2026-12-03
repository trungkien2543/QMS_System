using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.TicketNumberRule
{
    // Không cho đổi Scope và đối tượng gắn (đơn vị/dịch vụ)
    public class UpdateTicketNumberingRuleRequest
    {
        [EnumDataType(typeof(NumberingCodeSource), ErrorMessage = "Nguồn mã không hợp lệ")]
        public NumberingCodeSource CodeSource { get; set; }

        [RegularExpression(@"^[A-Za-z0-9_-]{3}$", ErrorMessage = "Mã gồm đúng 3 ký tự: chữ, số, \"-\" hoặc \"_\"")]
        public string? ManualCode { get; set; }

        [EnumDataType(typeof(NumberingCodePosition), ErrorMessage = "Vị trí mã không hợp lệ")]
        public NumberingCodePosition CodePosition { get; set; }

        [Range(1, 99999, ErrorMessage = "Số bắt đầu từ 1 đến 99999")]
        public int StartNumber { get; set; } = 1;
    }
}
