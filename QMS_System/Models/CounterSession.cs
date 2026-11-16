namespace QMS_System.Models
{
    public class CounterSession
    {
        public long Id { get; set; }

        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? EndedAt { get; set; }   // null = đang làm

        // FK
        public int AccountId { get; set; }
        public Account Account { get; set; } = default!;

        public string CounterCode { get; set; } = default!;
        public Counter Counter { get; set; } = default!;

        public ICollection<TicketHandling> TicketHandlings { get; set; } = new List<TicketHandling>();
    }
}