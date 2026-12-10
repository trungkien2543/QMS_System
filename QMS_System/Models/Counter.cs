using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum CounterStatus
    {
        Inactive = 0,
        Active = 1
    }

    public enum CounterOperatingStatus
    {
        Offline = 0,      // Không làm việc
        Processing = 1,   // Đang xử lý
        Closed = 2,       // Đóng quầy
        Paused = 3        // Ngưng tiếp nhận
    }

    public class Counter
    {
        [Required(ErrorMessage = "Mã quầy không được để trống")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;   // PK

        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        [Required(ErrorMessage = "Tên quầy không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        [StringLength(500)]
        public string? Description { get; set; }

        public CounterStatus Status { get; set; } = CounterStatus.Active;

        // Thời điểm ngưng nhận số, dùng để tự bật lại khi qua ngày mới
        public DateTimeOffset? PausedAt { get; set; }


        public CounterOperatingStatus OperatingStatus { get; set; } = CounterOperatingStatus.Offline;

        public ICollection<Service> Services { get; set; } = new List<Service>();
        public ICollection<Device> Devices { get; set; } = new List<Device>();

        public ICollection<Account> Accounts { get; set; } = new List<Account>();
        public ICollection<CounterSession> Sessions { get; set; } = new List<CounterSession>();
        public ICollection<TicketHandling> TicketHandlings { get; set; } = new List<TicketHandling>();

    }
}