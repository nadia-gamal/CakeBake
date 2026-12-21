using CakeBake.Enums;

namespace CakeBake.Interfaces
{
    public sealed record OtpIssueResult(bool Issued, string? Code);

    public interface IOtpService
    {
        Task<OtpIssueResult> IssueAsync(string userId, OtpPurpose purpose);

        Task<bool> VerifyAndConsumeAsync(string userId, string code, OtpPurpose purpose);
    }
}
