using QMS_System.Models;

namespace QMS_System.ViewModels.Service
{
    public class ServiceTicketResponse
    {
        public long Id { get; set; }
        public string Number { get; set; } = default!;
        public TicketStatus Status { get; set; }
        public DateTimeOffset IssuedAt { get; set; }

        // Lần xử lý gần nhất (null nếu chưa chia quầy)
        public HandlingStatus? HandlingStatus { get; set; }
        public string? CounterCode { get; set; }
        public string? CounterName { get; set; }
        public string? HandlerName { get; set; }
        public DateTimeOffset? HandlingStartedAt { get; set; }
        public DateTimeOffset? HandlingEndedAt { get; set; }
    }
}
