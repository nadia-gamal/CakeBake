using CakeBake.Enums;
using CakeBake.Exceptions;
using CakeBake.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CakeBake.Tests.TestSupport;

public sealed record SentEmail(string To, string Subject, OtpPurpose Purpose);

public sealed class FakeEmailService : IEmailService
{
    public List<SentEmail> Sent { get; } = [];
    public bool ThrowOnSend { get; set; }

    public Task SendEmailAsync(string toEmail, string subject, string body, string userId, OtpPurpose purpose)
    {
        if (ThrowOnSend)
        {
            throw new InvalidOperationException("Configured email failure.");
        }

        Sent.Add(new SentEmail(toEmail, subject, purpose));
        return Task.CompletedTask;
    }
}

public sealed class FakeCloudinaryService : ICloudinaryService
{
    public string? Url { get; set; } = "https://images.example.test/test.png";
    public bool ThrowOnUpload { get; set; }

    public Task<string?> UploadImageAsync(IFormFile file)
    {
        if (ThrowOnUpload)
        {
            throw new ImageUploadFailedException("Configured image upload failure.");
        }

        return Task.FromResult(Url);
    }
}
