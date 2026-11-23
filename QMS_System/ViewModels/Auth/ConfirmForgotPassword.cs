using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Auth
{
    public class ConfirmForgotPassword
    {
        [Required(ErrorMessage = "Token không được để trống")]
        public string Token { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu mới không được để trống")]
        [MinLength(8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự")]
        public string NewPassword { get; set; } = default!;
    }
}
