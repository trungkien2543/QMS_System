using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Customer
{
    public class VerifyOtpRequest
    {
        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Mã OTP không được để trống")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã OTP gồm 6 chữ số")]
        public string Code { get; set; } = default!;
    }
}
