using QMS_System.Models;

namespace QMS_System.ViewModels.TransferTicket
{
    public class TicketTransferResponse
    {
        public long Id { get; set; }
        public long TicketId { get; set; }
        public string TicketNumber { get; set; } = default!;
        public string ServiceCode { get; set; } = default!;
        public string ServiceName { get; set; } = default!;
        public string FromCounterCode { get; set; } = default!;
        public string FromCounterName { get; set; } = default!;
        public string ToCounterCode { get; set; } = default!;
        public string ToCounterName { get; set; } = default!;
        public TicketTransferStatus Status { get; set; }
        public DateTimeOffset RequestedAt { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? RespondedAt { get; set; }
        public string? RejectReason { get; set; }
    }
}
