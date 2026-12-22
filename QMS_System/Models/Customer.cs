using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum CustomerStatus
    {
        Inactive = 0,
        Active = 1
    }

    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = default!;

        [StringLength(12, MinimumLength = 9)]
        [RegularExpression(@"^\d{9}$|^\d{12}$", ErrorMessage = "CCCD/CMND phải gồm 9 hoặc 12 chữ số")]
        public string? CCCD { get; set; }

        [StringLength(255)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        [StringLength(20)]
        [RegularExpression(@"^(0|\+84)(3|5|7|8|9)\d{8}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        public CustomerStatus Status { get; set; } = CustomerStatus.Active;

        public DateTimeOffset? SignUpAt { get; set; }   // thời gian đăng ký

        // FK tới Unit (Unit có PK là Code)
        [StringLength(50)]
        public string? UnitCode { get; set; }
        public Unit? Unit { get; set; }

        // Navigation tập hợp
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        public ICollection<NotificationRecipient> NotificationRecipients { get; set; } = new List<NotificationRecipient>();
    }
}