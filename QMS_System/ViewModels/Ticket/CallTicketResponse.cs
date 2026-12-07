using QMS_System.Models;

namespace QMS_System.ViewModels.Ticket
{
    public class CallTicketResponse
    {
        public long HandlingId { get; set; }
        public long TicketId { get; set; }
        public string TicketNumber { get; set; } = default!;
        public string CounterCode { get; set; } = default!;
        public string CounterName { get; set; } = default!;
        public HandlingStatus Status { get; set; }
        public int CallCount { get; set; }
        public DateTimeOffset? CalledAt { get; set; }
        public DateTimeOffset? LastCalledAt { get; set; }

        // Âm thanh gọi số, dạng data:audio/wav;base64,...
        public string SoundUrl { get; set; } = default!;
    }
}
