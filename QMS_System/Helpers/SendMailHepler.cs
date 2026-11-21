using MailKit;
using MailKit.Security;
using MimeKit;

namespace SendEmail.Helpers
{
    public class SendMailHepler
    {
        public string SendEMailWithMailKit(List<string> mailTos, string subject, string smtpServer, string sender, string content,
            string password, string header, string footer, int portNum, string title, string greeting, byte[]? fileBytes = null)
        {
            try
            {
                var email = new MimeKit.MimeMessage();

                email.From.Add(MimeKit.MailboxAddress.Parse(sender));
                foreach (var mail in mailTos)
                {
                    email.To.Add(MimeKit.MailboxAddress.Parse(mail));
                }
                email.Subject = subject;

                var SmtpServer = new MailKit.Net.Smtp.SmtpClient();
                var builder = new BodyBuilder
                {
                    HtmlBody = content
                };

                if (fileBytes != null)
                {
                    using var stream = new MemoryStream(fileBytes);
                    builder.Attachments.Add("PurchaseSheet.pdf", stream, ContentType.Parse("application/pdf"));
                }
                email.Body = builder.ToMessageBody();
                SmtpServer.Connect(smtpServer, portNum, SecureSocketOptions.StartTls);
                SmtpServer.Authenticate(sender, password);

                SmtpServer.Send(email);
                SmtpServer.Disconnect(true);
                return "Mails send successfully to all clients";
            }
            catch (Exception ex)
            {
                return ex.ToString();
            }
        }
    }
}
