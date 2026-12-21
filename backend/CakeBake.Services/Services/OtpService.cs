using System.Security.Cryptography;
using System.Text;
using CakeBake.Configurations;
using CakeBake.Data;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CakeBake.Services
{
    public class OtpService : IOtpService
    {
        private readonly ApplicationDbContext _context;
        private readonly byte[] _hmacKey;
        private readonly ILogger<OtpService> _logger;

        public OtpService(
            ApplicationDbContext context,
            IOptions<OtpSettings> options,
            ILogger<OtpService> logger)
        {
            _context = context;
            _hmacKey = Encoding.UTF8.GetBytes(options.Value.HmacKey);
            _logger = logger;
        }

        public async Task<OtpIssueResult> IssueAsync(string userId, OtpPurpose purpose)
        {
            var latestCode = await _context.OtpCodes
                .AsNoTracking()
                .Where(otp => otp.UserId == userId && otp.Purpose == purpose)
                .OrderByDescending(otp => otp.Id)
                .FirstOrDefaultAsync();
            var now = DateTime.UtcNow;
            if (latestCode != null && latestCode.ExpireAt.AddMinutes(-10) > now.AddSeconds(-60))
            {
                _logger.LogInformation("OTP cooldown skipped sending for UserId {UserId}", userId);
                return new OtpIssueResult(false, null);
            }

            var existingCodes = await _context.OtpCodes
                .Where(otp => otp.UserId == userId && otp.Purpose == purpose && !otp.IsUsed)
                .ToListAsync();

            foreach (var existingCode in existingCodes)
            {
                existingCode.IsUsed = true;
            }

            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var codeHash = HashCode(code);

            _context.OtpCodes.Add(new OtpCode
            {
                UserId = userId,
                Purpose = purpose,
                CodeHash = codeHash,
                ExpireAt = now.AddMinutes(10),
                IsUsed = false
            });

            await _context.SaveChangesAsync();

            return new OtpIssueResult(true, code);
        }

        public async Task<bool> VerifyAndConsumeAsync(string userId, string code, OtpPurpose purpose)
        {
            var now = DateTime.UtcNow;
            var otp = await _context.OtpCodes
                .Where(candidate => candidate.UserId == userId &&
                    candidate.Purpose == purpose &&
                    !candidate.IsUsed &&
                    candidate.ExpireAt > now)
                .OrderByDescending(candidate => candidate.Id)
                .FirstOrDefaultAsync();

            if (otp == null)
            {
                return false;
            }

            var expectedHash = Convert.FromHexString(otp.CodeHash);
            var actualHash = Convert.FromHexString(HashCode(code));

            if (!CryptographicOperations.FixedTimeEquals(expectedHash, actualHash))
            {
                return false;
            }

            otp.IsUsed = true;
            await _context.SaveChangesAsync();

            return true;
        }

        private string HashCode(string code)
        {
            var hash = HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes(code));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}
