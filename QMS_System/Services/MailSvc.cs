using QMS_System.Models;
using QMS_System.Services.Interfaces;
using SendEmail.Helpers;
using System.Net;

namespace QMS_System.Services
{
    public class MailSvc : IMailSvc
    {
        private const string _section = "EmailConfig";

        // Chuỗi SendMailHepler trả về khi gửi thành công; khác chuỗi này là có lỗi
        private const string _successMessage = "Mails send successfully to all clients";

        private readonly IConfiguration _configuration;
        private readonly SendMailHepler _mailHelper;
        private readonly ILogger<MailSvc> _logger;

        public MailSvc(IConfiguration configuration, SendMailHepler mailHelper, ILogger<MailSvc> logger)
        {
            _configuration = configuration;
            _mailHelper = mailHelper;
            _logger = logger;
        }

        public bool SendAccountCreated(Account account, string password)
        {
            var fullName = WebUtility.HtmlEncode(account.FullName);
            var userName = WebUtility.HtmlEncode(account.UserName);
            var pass = WebUtility.HtmlEncode(password);

            var body = $"""
                <p>Xin chào <b>{fullName}</b>,</p>
                <p>Tài khoản của bạn trên hệ thống QMS đã được tạo. Thông tin đăng nhập:</p>
                <ul>
                    <li>Tên đăng nhập: <b>{userName}</b></li>
                    <li>Mật khẩu: <b>{pass}</b></li>
                </ul>
                <p>Vui lòng đổi mật khẩu sau lần đăng nhập đầu tiên.</p>
                """;

            return Send(account.Email, "Thông tin tài khoản hệ thống QMS", body);
        }

        public bool SendPasswordResetLink(Account account, string resetLink)
        {
            var fullName = WebUtility.HtmlEncode(account.FullName);
            var safeLink = WebUtility.HtmlEncode(resetLink);

            var body = $"""
                <p>Xin chào <b>{fullName}</b>,</p>

                <p>
                    Chúng tôi nhận được yêu cầu đặt lại mật khẩu
                    cho tài khoản QMS của bạn.
                </p>

                <p>
                    Vui lòng nhấn vào liên kết bên dưới để đặt lại mật khẩu:
                </p>

                <p>
                    <a href="{safeLink}"
                       style="display:inline-block;
                              padding:12px 20px;
                              background-color:#0d6efd;
                              color:#ffffff;
                              text-decoration:none;
                              border-radius:6px;">
                        Đặt lại mật khẩu
                    </a>
                </p>

                <p>
                    Nếu không thể nhấn nút, bạn có thể sao chép liên kết sau:
                </p>

                <p>{safeLink}</p>

                <p>
                    Liên kết này chỉ có hiệu lực trong thời gian quy định.
                    Sau khi hết hạn, bạn cần gửi lại yêu cầu đặt lại mật khẩu.
                </p>

                <p>
                    Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email.
                    Mật khẩu hiện tại của bạn vẫn được giữ nguyên.
                </p>

                <p>Trân trọng,<br/>Đội ngũ QMS</p>
                """;

            return Send(
                account.Email,
                "Yêu cầu đặt lại mật khẩu QMS",
                body
            );
        }

        // Gửi mail chung: đọc cấu hình SMTP từ appsettings rồi gọi SendMailHepler
        private bool Send(string to, string subject, string content)
        {
            var smtpServer = _configuration[$"{_section}:SmtpServer"];
            var sender = _configuration[$"{_section}:Sender"];
            var smtpPassword = _configuration[$"{_section}:Password"];
            var port = _configuration.GetValue<int?>($"{_section}:Port") ?? 587;

            if (string.IsNullOrWhiteSpace(smtpServer)
                || string.IsNullOrWhiteSpace(sender)
                || string.IsNullOrWhiteSpace(smtpPassword))
            {
                _logger.LogError("Thiếu cấu hình mail trong appsettings (section {Section})", _section);
                return false;
            }

            var result = _mailHelper.SendEMailWithMailKit(
                mailTos: new List<string> { to },
                subject: subject,
                smtpServer: smtpServer,
                sender: sender,
                content: content,
                password: smtpPassword,
                header: string.Empty,
                footer: string.Empty,
                portNum: port,
                title: string.Empty,
                greeting: string.Empty
            );

            if (result != _successMessage)
            {
                _logger.LogError("Gửi mail tới {To} thất bại: {Result}", to, result);
                return false;
            }

            return true;
        }
    }
}
