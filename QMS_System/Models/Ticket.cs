using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum TicketDistributionType
    {
        Hour = 0,        // theo khung giờ trong ngày (0-23)
        DayOfWeek = 1    // theo ngày trong tuần (Thứ 2 → Chủ nhật)
    }

    public enum TicketStatus
    {
        Waiting = 0,      // đang chờ
        InProgress = 1,   // đang có quầy gọi/xử lý
        Completed = 2,    // hoàn tất
        Skipped = 3,      // bỏ qua
        Cancelled = 4,    // hủy
        Transferred = 5   // đang chuyển quầy, chờ quầy mới tiếp nhận
    }

    public class Ticket
    {
        public long Id { get; set; }

        [Required]
        [StringLength(20)]
        public string Number { get; set; } = default!;   // ví dụ "A012", "CCCD-005"

        public TicketStatus Status { get; set; } = TicketStatus.Waiting;

        [StringLength(500)]
        public string? ReasonCancelled { get; set; }

        public DateTimeOffset IssuedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }

        // Số ưu tiên được gọi trước các số thường
        public bool IsPriority { get; set; }

        // Khóa ngoại
        [Required]
        [StringLength(50)]
        public string ServiceCode { get; set; } = default!;
        public Service Service { get; set; } = default!;

        public long? BookingId { get; set; }              // null nếu bốc số trực tiếp
        public Booking? Booking { get; set; }

        public ICollection<TicketHandling> TicketHandlings { get; set; } = new List<TicketHandling>();
    }
}
