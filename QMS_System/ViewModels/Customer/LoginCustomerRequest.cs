using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Customer
{
    public class LoginCustomerRequest
    {
        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        public string Password { get; set; } = default!;
    }
}
