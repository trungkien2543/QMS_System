using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Auth
{
    public class ForgotPassword
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống")]
        public string UserName { get; set; } = default!;
    }
}
