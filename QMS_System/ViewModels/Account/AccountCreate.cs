using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Account
{
    public class AccountCreate
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
        [StringLength(50, MinimumLength = 4)]
        [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Tên đăng nhập chỉ gồm chữ, số, dấu chấm, gạch ngang, gạch dưới")]
        public string UserName { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự")]
        public string Password { get; set; } = default!;

        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(100)]
        public string FullName { get; set; } = default!;

        [Required(ErrorMessage = "Email không được để trống")]
        [StringLength(255)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = default!;

        [StringLength(20)]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Đơn vị không được để trống")]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;

        [Required]
        public int RoleId { get; set; }

        // Quầy được phân khi cấp tài khoản. Để trống với quản trị / bộ phận không ngồi quầy
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã quầy chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string? CounterCode { get; set; }


        [EnumDataType(typeof(AccountStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public AccountStatus Status { get; set; } = AccountStatus.Active;
    }
}
