using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum ServiceStatus
    {
        Inactive = 0,
        Active = 1
    }

    public enum CounterAssignmentMode
    {
        AtIssue = 0,   
        AtCall = 1   
    }

    public class Service
    {
        [Required(ErrorMessage = "Mã dịch vụ không được để trống")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;   // PK


        [Required(ErrorMessage = "Tên dịch vụ không được để trống")]
        [StringLength(255)]
        public string Name { get; set; } = default!;

        [StringLength(1000)]
        public string? Description { get; set; }
        
        public byte[]? Image { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Thời gian xử lý không hợp lệ")]
        public int AverageProcessingSeconds { get; set; }

        public CounterAssignmentMode CounterAssignmentMode { get; set; } = CounterAssignmentMode.AtIssue;

        public ServiceStatus Status { get; set; } = ServiceStatus.Active;


        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        public ICollection<Counter> Counters { get; set; } = new List<Counter>();
        public ICollection<Device> Devices { get; set; } = new List<Device>();   // kiosk cung cấp dịch vụ
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public TicketNumberingRule? NumberingRule { get; set; }

    }
}