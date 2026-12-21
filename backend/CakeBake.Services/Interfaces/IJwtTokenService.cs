using CakeBake.Models;
using CakeBake.ViewModels.Account;

namespace CakeBake.Interfaces;

public interface IJwtTokenService
{
    TokenResponse CreateToken(ApplicationUser user, IReadOnlyCollection<string> roles, bool rememberMe);
}
