using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum AccountStatus
    {
        Inactive = 0,
        Active = 1,
        Locked = 2
    }

    public class Account
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
        [StringLength(50, MinimumLength = 4)]
        [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Tên đăng nhập chỉ gồm chữ, số, dấu chấm, gạch ngang, gạch dưới")]
        public string UserName { get; set; } = default!;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = default!;

        [StringLength(255)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        [StringLength(20)]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(100)]
        public string FullName { get; set; } = default!;

        [StringLength(500)]
        public byte[]? Avatar { get; set; }

        // FK tới Unit (Unit có PK là Code)
        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        public int RoleId { get; set; }
        public Role Role { get; set; } = default!;

        public AccountStatus Status { get; set; } = AccountStatus.Active;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? LastLoginAt { get; set; }

        // Navigation
        // Các quầy được phân cho tài khoản (quản trị/bộ phận không ngồi quầy thì để trống)
        public ICollection<Counter> Counters { get; set; } = new List<Counter>();

        public ICollection<News> News { get; set; } = new List<News>();

        public ICollection<CounterSession> CounterSessions { get; set; } = new List<CounterSession>();

        public ICollection<Notification> CreatedNotifications { get; set; } = new List<Notification>();
    }
}