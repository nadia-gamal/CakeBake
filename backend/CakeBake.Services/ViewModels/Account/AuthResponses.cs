namespace CakeBake.ViewModels.Account;

public sealed record MessageResponse(string Message);

public sealed record TokenResponse(
    string AccessToken,
    DateTime ExpiresAt,
    string Email,
    string FullName,
    string[] Roles);

public sealed record CurrentUserResponse(
    string Id,
    string? Email,
    string FullName,
    string? ImageUrl,
    IList<string> Roles);
