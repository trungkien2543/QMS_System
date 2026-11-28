using QMS_System.Models;

namespace QMS_System.ViewModels.Service
{
    public class ServiceTicketFilterRequest
    {
        // Tìm trên: số thứ tự, mã quầy, tên quầy, tên người xử lý
        public string? Keyword { get; set; }

        public TicketStatus? Status { get; set; }

        // Thời gian cấp
        public DateTimeOffset? IssuedFrom { get; set; }
        public DateTimeOffset? IssuedTo { get; set; }

        // Thời gian xử lý (theo thời điểm bắt đầu xử lý)
        public DateTimeOffset? HandlingFrom { get; set; }
        public DateTimeOffset? HandlingTo { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}
