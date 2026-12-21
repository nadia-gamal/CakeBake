using CakeBake.Enums;

namespace CakeBake.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(
            string toEmail,
            string subject,
            string body,
            string userId,
            OtpPurpose purpose);
    }
}