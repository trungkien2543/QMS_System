using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Customer
{
    public class RegisterCustomerRequest
    {
        [Required(ErrorMessage = "Họ tên không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        [Required(ErrorMessage = "Email không được để trống")]
        [StringLength(255)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự")]
        public string Password { get; set; } = default!;

        [RegularExpression(@"^\d{9}$|^\d{12}$", ErrorMessage = "CCCD/CMND phải gồm 9 hoặc 12 chữ số")]
        public string? CCCD { get; set; }

        [RegularExpression(@"^(0|\+84)(3|5|7|8|9)\d{8}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        [StringLength(50)]
        public string? UnitCode { get; set; }
    }
}
