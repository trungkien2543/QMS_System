using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Customer
{
    public class ForgotPasswordCustomerRequest
    {
        [Required(ErrorMessage = "Email không được để trống")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = default!;
    }
}
