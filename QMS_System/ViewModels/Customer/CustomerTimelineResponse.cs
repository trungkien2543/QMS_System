namespace QMS_System.ViewModels.Customer
{
    public class CustomerTimelineResponse
    {
        // SignUp, Booking, TicketIssued, Called, Serving, Completed, Transferred, Skipped, Cancelled
        public string Type { get; set; } = default!;
        public DateTimeOffset Time { get; set; }
        public string Title { get; set; } = default!;
        public string? Description { get; set; }
        public string? TicketNumber { get; set; }
        public string? ServiceName { get; set; }
        public string? CounterName { get; set; }
        public string? StaffName { get; set; }
    }
}
