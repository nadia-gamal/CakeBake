using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CakeBake.Configurations;
using CakeBake.Constants;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.ViewModels.Account;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CakeBake.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings settings;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        settings = options.Value;
    }

    public TokenResponse CreateToken(ApplicationUser user, IReadOnlyCollection<string> roles, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email!),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtClaimTypes.SecurityStamp, user.SecurityStamp!)
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key));
        var expires = DateTime.UtcNow.Add(rememberMe ? TimeSpan.FromDays(14) : TimeSpan.FromHours(8));
        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            expires: expires,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new TokenResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            expires,
            user.Email!,
            user.FullName,
            roles.ToArray());
    }
}
