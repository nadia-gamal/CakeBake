using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CakeBake.Constants;
using CakeBake.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace CakeBake.Api.Security;

public sealed class JwtUserValidator
{
    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var userId = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var securityStamp = context.Principal?.FindFirst(JwtClaimTypes.SecurityStamp)?.Value;
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(securityStamp))
        {
            Reject(context, userId);
            return;
        }

        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByIdAsync(userId);
        if (user is null
            || string.IsNullOrEmpty(user.SecurityStamp)
            || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(securityStamp),
                Encoding.UTF8.GetBytes(user.SecurityStamp))
            || (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow)
            || !user.EmailConfirmed)
        {
            Reject(context, userId);
        }
    }

    private static void Reject(TokenValidatedContext context, string? userId)
    {
        context.HttpContext.RequestServices
            .GetRequiredService<ILogger<JwtUserValidator>>()
            .LogWarning("JWT rejected for UserId {UserId}", userId);
        context.Fail("Invalid token.");
    }
}
