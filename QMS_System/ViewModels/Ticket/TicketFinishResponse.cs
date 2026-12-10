using QMS_System.Models;

namespace QMS_System.ViewModels.Ticket
{
    public class TicketFinishResponse
    {
        public long HandlingId { get; set; }
        public long TicketId { get; set; }
        public string TicketNumber { get; set; } = default!;
        public string CounterCode { get; set; } = default!;
        public HandlingStatus HandlingStatus { get; set; }
        public TicketStatus TicketStatus { get; set; }
        public DateTimeOffset? EndedAt { get; set; }
    }
}
