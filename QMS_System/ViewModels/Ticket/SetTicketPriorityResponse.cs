namespace QMS_System.ViewModels.Ticket
{
    public class SetTicketPriorityResponse
    {
        public long TicketId { get; set; }
        public string TicketNumber { get; set; } = default!;
        public string ServiceCode { get; set; } = default!;
        public bool IsPriority { get; set; }
        public DateTimeOffset IssuedAt { get; set; }
    }
}
