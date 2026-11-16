using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum HandlingStatus
    {
        Assigned = 0,      // đã chia quầy, chờ staff gọi
        Called = 1,        // đã gọi
        Serving = 2,       // đang xử lý
        Completed = 3,     // hoàn tất
        Transferred = 4,   // đã chuyển quầy khác
        Skipped = 5        // bỏ qua
    }

    public class TicketHandling
    {
        public long Id { get; set; }

        public HandlingStatus Status { get; set; } = HandlingStatus.Assigned;

        public int CallCount { get; set; }

        public DateTimeOffset? CalledAt { get; set; }
        public DateTimeOffset? LastCalledAt { get; set; }
        public DateTimeOffset? StartedAt { get; set; }
        public DateTimeOffset? EndedAt { get; set; }      // null = đang mở

        // Khóa ngoại
        public long TicketId { get; set; }
        public Ticket Ticket { get; set; } = default!;

        [Required]
        [StringLength(50)]
        public string CounterCode { get; set; } = default!;   // quầy được giao
        public Counter Counter { get; set; } = default!;

        public long? CounterSessionId { get; set; }           // null cho đến khi staff gọi
        public CounterSession? CounterSession { get; set; }

        public long? TransferredFromHandlingId { get; set; }  // null nếu không phải chuyển quầy
        public TicketHandling? TransferredFromHandling { get; set; }

        public TicketFeedback? Feedback { get; set; }
    }
}