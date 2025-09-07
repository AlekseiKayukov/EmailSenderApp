using EmailSenderApp.Models;
using System.Net;
using System.Net.Mail;

namespace EmailSenderApp.Services
{
    public class EmailService
    {
        private readonly EmailAccountModel _account;

        public EmailService(EmailAccountModel account)
        {
            _account = account;
        }

        public async Task SendEmailAsync(
            string recipient,
            string subject,
            string body,
            IEnumerable<string> attachments,
            CancellationToken token)
        {
            using var smtpClient = new SmtpClient(_account.SmtpServer, _account.SmtpPort)
            {
                Credentials = new NetworkCredential(_account.Login, _account.Password),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress(_account.Login),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            mail.To.Add(recipient);

            foreach (var path in attachments)
            {
                try { mail.Attachments.Add(new Attachment(path)); }
                catch { /* игнорируем */ }
            }

            await smtpClient.SendMailAsync(mail, token);
        }
    }
}
