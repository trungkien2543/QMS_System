using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Auth
{
    public class Login
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
        public string UserName { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu không được để trống")]
        public string Password { get; set; } = default!;
    }
}
