using CakeBake.Configurations;
using CakeBake.Enums;
using CakeBake.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace CakeBake.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> options, ILogger<EmailService> logger)
        {
            _emailSettings = options.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string body,
            string userId,
            OtpPurpose purpose)
        {
            try
            {
                var email = new MimeMessage();
                email.From.Add(
                    new MailboxAddress(
                        _emailSettings.SenderName,
                        _emailSettings.SenderEmail));
                email.To.Add(MailboxAddress.Parse(toEmail));
                email.Subject = subject;
                email.Body = new TextPart("html")
                {
                    Text = body
                };

                using var smtp = new SmtpClient();
                smtp.CheckCertificateRevocation = _emailSettings.CheckCertificateRevocation;
                await smtp.ConnectAsync(
                    _emailSettings.SmtpServer,
                    _emailSettings.Port,
                    SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(
                    _emailSettings.SenderEmail,
                    _emailSettings.Password);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Email sending failed for purpose {Purpose}, UserId {UserId}",
                    purpose,
                    userId);
                throw;
            }
        }
    }
}