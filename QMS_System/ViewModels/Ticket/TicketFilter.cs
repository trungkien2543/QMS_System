using QMS_System.Models;

namespace QMS_System.ViewModels.Ticket
{
    public class TicketFilter
    {
        public string? Keyword { get; set; }          // số phiếu
        public string? ServiceCode { get; set; }
        public string? CounterCode { get; set; }

        // true: số ưu tiên đang chờ lên đầu danh sách. Mặc định false: sắp theo giờ cấp mới nhất trước
        public bool PriorityFirst { get; set; }

        public bool? IsPriority { get; set; }

        public TicketStatus? Status { get; set; }
        public DateTimeOffset? IssuedFrom { get; set; }
        public DateTimeOffset? IssuedTo { get; set; }
    }
}
