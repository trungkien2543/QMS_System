using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;


namespace QMS_System.Models
{
    public enum UnitStatus
    {
        Inactive = 0,
        Active = 1
    }

    public class Unit
    {
        [Required(ErrorMessage = "Mã đơn vị không được để trống")]
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;   // PK, cấu hình ở MyDbContext

        [Required]
        [StringLength(255)]
        public string Name { get; set; } = default!;

        [StringLength(100)]
        public string? DisplayName { get; set; }

        [StringLength(20)]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        [StringLength(255)]
        [EmailAddress]
        public string? Email { get; set; }

        [StringLength(255)]
        public string? Slogan { get; set; }

        [StringLength(255)]
        [Url]
        public string? Website { get; set; }

        public UnitStatus Status { get; set; } = UnitStatus.Active;
        public DateTimeOffset CreatedAt { get; set; }

        public ICollection<Service> Services { get; set; } = new List<Service>();
        public ICollection<Device> Devices { get; set; } = new List<Device>();
        public ICollection<Account> Accounts { get; set; } = new List<Account>();
        public ICollection<News> News { get; set; } = new List<News>();
        public ICollection<Counter> Counters { get; set; } = new List<Counter>();

        public ICollection<Customer> Customers { get; set; } = new List<Customer>();

        public TicketNumberingRule? NumberingRule { get; set; }


    }
}
