using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Metrics;

namespace QMS_System.Models
{
    public enum DeviceType
    {
        CenterScreen = 0,    
        CounterScreen = 1,   
        Kiosk = 2,           
        FeedbackDevice = 3   
    }

    public enum DeviceStatus
    {
        Inactive = 0,
        Active = 1
    }
    public class Device
    {
        [Required(ErrorMessage = "Mã thiết bị không được để trống")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;

        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        [Required(ErrorMessage = "Tên thiết bị không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        public DeviceType Type { get; set; }

        public DeviceStatus Status { get; set; } = DeviceStatus.Active;

        public DateTimeOffset? LastHeartbeatAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; }

        public ICollection<Counter> Counters { get; set; } = new List<Counter>();
        public ICollection<Service> Services { get; set; } = new List<Service>();
    }
}
