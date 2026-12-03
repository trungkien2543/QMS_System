using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum NumberingScope
    {
        System = 0,   // chung cho hệ thống
        Service = 1   // riêng theo dịch vụ
    }

    public enum NumberingCodeSource
    {
        ServiceCode = 0,   // lấy từ mã dịch vụ
        Manual = 1         // nhập tay
    }

    public enum NumberingCodePosition
    {
        Prefix = 0,        // mã đặt đầu: ABC00012
        Suffix = 1         // mã đặt cuối: 00012ABC
    }

    public class TicketNumberingRule
    {
        public int Id { get; set; }

        public NumberingScope Scope { get; set; }

        // Chỉ có khi Scope = System (quy tắc chung của đơn vị)
        [StringLength(50)]
        public string? UnitCode { get; set; }
        public Unit? Unit { get; set; }

        // Chỉ có khi Scope = Service (quy tắc riêng của dịch vụ)
        [StringLength(50)]
        public string? ServiceCode { get; set; }
        public Service? Service { get; set; }

        public NumberingCodeSource CodeSource { get; set; } = NumberingCodeSource.ServiceCode;

        // Chỉ có khi CodeSource = Manual, đúng 3 ký tự
        [StringLength(3, MinimumLength = 3)]
        [RegularExpression(@"^[A-Za-z0-9_-]{3}$", ErrorMessage = "Mã gồm đúng 3 ký tự: chữ, số, \"-\" hoặc \"_\"")]
        public string? ManualCode { get; set; }

        public NumberingCodePosition CodePosition { get; set; } = NumberingCodePosition.Prefix;

        [Range(1, 99999, ErrorMessage = "Số bắt đầu từ 1 đến 99999")]
        public int StartNumber { get; set; } = 1;

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }

        // Navigation
        public ICollection<TicketSequence> Sequences { get; set; } = new List<TicketSequence>();
    }

    // Bộ đếm theo (quy tắc, ngày). Sang ngày mới có dòng mới, bắt đầu từ StartNumber
    public class TicketSequence
    {
        public long Id { get; set; }

        public int RuleId { get; set; }
        public TicketNumberingRule Rule { get; set; } = default!;

        // 00:00 của ngày cấp số, theo giờ Việt Nam (+07:00)
        public DateTimeOffset Date { get; set; }

        public int LastNumber { get; set; }
    }
}
