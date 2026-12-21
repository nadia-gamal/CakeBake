using CakeBake.Common;
using CakeBake.ViewModels.Account;

namespace CakeBake.Interfaces;

public interface IAuthService
{
    Task<Result<MessageResponse>> RegisterAsync(string fullName, string email, string password, string confirmPassword);

    Task<Result<TokenResponse>> LoginAsync(string email, string password, bool rememberMe);

    Task<Result<CurrentUserResponse?>> GetCurrentUserAsync(string userId);

    Task<Result<MessageResponse>> LogoutAsync(string userId);

    Task<Result<MessageResponse>> VerifyOtpAsync(string email, string otp);

    Task<Result<MessageResponse>> ResendOtpAsync(string email);

    Task<Result<MessageResponse>> ForgotPasswordAsync(string email);

    Task<Result<MessageResponse>> ResetPasswordAsync(string email, string otp, string newPassword, string confirmPassword);
}
