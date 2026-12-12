using QMS_System.Models;

namespace QMS_System.ViewModels.Ticket
{
    public class TicketResponse
    {
        public long Id { get; set; }
        public string Number { get; set; } = default!;
        public TicketStatus Status { get; set; }
        public string ServiceCode { get; set; } = default!;
        public string ServiceName { get; set; } = default!;
        public DateTimeOffset IssuedAt { get; set; }
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? StaffName { get; set; }        // người xử lý
        public string? CustomerName { get; set; }     // người thực hiện
        public string? CounterCode { get; set; }
        public string? CounterName { get; set; }
        public string? ReasonCancelled { get; set; }
        public bool IsPriority { get; set; }
        public int EstimatedWaitSeconds { get; set; }
        public DateTimeOffset EstimatedServeAt { get; set; }

    }
}
