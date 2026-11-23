using QMS_System.Models;

namespace QMS_System.Services.Interfaces
{
    public interface IMailSvc
    {
        // Gửi thông tin đăng nhập cho tài khoản vừa tạo. Trả về false nếu gửi thất bại (đã ghi log), không ném exception
        bool SendAccountCreated(Account account, string password);

        bool SendPasswordResetLink(Account account, string resetLink);

    }
}
