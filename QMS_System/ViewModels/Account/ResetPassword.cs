using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Account
{
    public class ResetPassword
    {
        [Required(ErrorMessage = "Mật khẩu mới không được để trống")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu tối thiểu 8 ký tự")]
        public string NewPassword { get; set; } = default!;
    }
}
