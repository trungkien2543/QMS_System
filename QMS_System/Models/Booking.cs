using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum BookingStatus
    {
        Booked = 0,      // đã đặt
        CheckedIn = 1,   // đã đến, đã sinh ticket
        Cancelled = 2,   // khách hủy
        Expired = 3      // quá giờ, không đến
    }

    public class Booking
    {
        public long Id { get; set; }

        public DateTimeOffset SlotStartAt { get; set; }
        public DateTimeOffset SlotEndAt { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Booked;

        [Required]
        [StringLength(100)]
        public string QrCode { get; set; } = default!;

        public DateTimeOffset CreatedAt { get; set; }

        // Khóa ngoại
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = default!;

        [Required]
        [StringLength(50)]
        public string ServiceCode { get; set; } = default!;
        public Service Service { get; set; } = default!;

        public Ticket? Ticket { get; set; }
    }
}