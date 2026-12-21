using System.Globalization;
using CakeBake.Common;
using CakeBake.Constants;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.ViewModels.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace CakeBake.Services;

public sealed class AuthService : IAuthService
{
    private const int MaxOtpAttempts = 5;
    private static readonly TimeSpan OtpLockDuration = TimeSpan.FromMinutes(15);

    private readonly UserManager<ApplicationUser> users;
    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly IEmailService email;
    private readonly IOtpService otpService;
    private readonly IMemoryCache cache;
    private readonly IJwtTokenService jwtTokenService;
    private readonly ILogger<AuthService> logger;

    public AuthService(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signInManager,
        IEmailService email,
        IOtpService otpService,
        IMemoryCache cache,
        IJwtTokenService jwtTokenService,
        ILogger<AuthService> logger)
    {
        this.users = users;
        this.signInManager = signInManager;
        this.email = email;
        this.otpService = otpService;
        this.cache = cache;
        this.jwtTokenService = jwtTokenService;
        this.logger = logger;
    }

    public async Task<Result<MessageResponse>> RegisterAsync(
        string fullName,
        string emailAddress,
        string password,
        string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(fullName)
            || string.IsNullOrWhiteSpace(emailAddress)
            || password != confirmPassword)
        {
            return Result<MessageResponse>.Failure(new Error(
                "InvalidRegistrationDetails",
                "Please provide valid registration details and matching passwords.",
                ErrorType.Validation));
        }

        var existing = await users.FindByEmailAsync(emailAddress);
        if (existing is not null)
        {
            if (!existing.EmailConfirmed)
            {
                await SendOtpAsync(
                    existing,
                    "CakeBake - Email Verification",
                    "Welcome back to CakeBake",
                    OtpPurpose.EmailVerification);
                return Succeeded("Account created. Please verify your email using the code we sent.");
            }

            return Result<MessageResponse>.Failure(new Error(
                "EmailAlreadyRegistered",
                "This email is already registered.",
                ErrorType.Conflict));
        }

        var user = new ApplicationUser
        {
            FullName = fullName.Trim(),
            UserName = emailAddress.Trim(),
            Email = emailAddress.Trim(),
            LockoutEnabled = true
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return IdentityFailure("Registration failed.", result.Errors);
        }

        await users.AddToRoleAsync(user, Roles.Customer);
        logger.LogInformation("User registered, UserId {UserId}", user.Id);
        await SendOtpAsync(
            user,
            "CakeBake - Email Verification",
            "Welcome to CakeBake",
            OtpPurpose.EmailVerification);

        return Succeeded("Account created. Please verify your email using the code we sent.");
    }

    public async Task<Result<TokenResponse>> LoginAsync(string emailAddress, string password, bool rememberMe)
    {
        var user = await users.FindByEmailAsync(emailAddress);
        if (user is null)
        {
            return LoginFailure();
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            logger.LogWarning("Account locked out, UserId {UserId}", user.Id);
            var retryAfter = user.LockoutEnd.HasValue
                ? user.LockoutEnd.Value - DateTimeOffset.UtcNow
                : TimeSpan.FromMinutes(15);
            if (retryAfter <= TimeSpan.Zero)
            {
                retryAfter = TimeSpan.FromSeconds(1);
            }

            retryAfter = TimeSpan.FromSeconds(Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)));
            return Result<TokenResponse>.Failure(new Error(
                "LoginLockedOut",
                "Too many failed attempts. Please try again in 15 minutes.",
                ErrorType.TooManyRequests,
                RetryAfter: retryAfter));
        }

        if (!signInResult.Succeeded)
        {
            logger.LogWarning("Login failed for UserId {UserId}", user.Id);
            return LoginFailure();
        }

        if (!user.EmailConfirmed)
        {
            return Result<TokenResponse>.Failure(new Error(
                "EmailNotVerified",
                "Please verify your email before signing in.",
                ErrorType.Unauthorized));
        }

        var roles = (await users.GetRolesAsync(user)).ToArray();
        return Result<TokenResponse>.Success(jwtTokenService.CreateToken(user, roles, rememberMe));
    }

    public async Task<Result<CurrentUserResponse?>> GetCurrentUserAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return Result<CurrentUserResponse?>.Success(null);
        }

        var roles = await users.GetRolesAsync(user);
        return Result<CurrentUserResponse?>.Success(new CurrentUserResponse(
            user.Id,
            user.Email,
            user.FullName,
            user.ImageUrl,
            roles));
    }

    public async Task<Result<MessageResponse>> LogoutAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return Result<MessageResponse>.Failure(new Error(
                "UserNotFound",
                "User not found.",
                ErrorType.NotFound));
        }

        var result = await users.UpdateSecurityStampAsync(user);
        return result.Succeeded
            ? Succeeded("Signed out. Remove the access token from the client.")
            : IdentityFailure("Unable to sign out.", result.Errors);
    }

    public async Task<Result<MessageResponse>> VerifyOtpAsync(string emailAddress, string otp)
    {
        var user = await users.FindByEmailAsync(emailAddress);
        if (user is null)
        {
            return Result<MessageResponse>.Failure(new Error(
                "UserNotFound",
                "User not found.",
                ErrorType.NotFound));
        }

        if (IsOtpLocked(user.Id))
        {
            return OtpLockedFailure();
        }

        if (!await otpService.VerifyAndConsumeAsync(user.Id, otp, OtpPurpose.EmailVerification))
        {
            RecordOtpFailure(user.Id);
            return InvalidOtpFailure();
        }

        cache.Remove(AttemptsKey(user.Id));
        user.EmailConfirmed = true;
        await users.UpdateAsync(user);
        return Succeeded("Email verified successfully. You can now sign in.");
    }

    public async Task<Result<MessageResponse>> ResendOtpAsync(string emailAddress)
    {
        var user = await users.FindByEmailAsync(emailAddress);
        if (user is not null && !user.EmailConfirmed)
        {
            await SendOtpAsync(
                user,
                "CakeBake - Verification Code",
                "Your new verification code",
                OtpPurpose.EmailVerification);
        }

        return Succeeded("A new verification code has been sent.");
    }

    public async Task<Result<MessageResponse>> ForgotPasswordAsync(string emailAddress)
    {
        var user = await users.FindByEmailAsync(emailAddress);
        if (user is not null)
        {
            await SendOtpAsync(
                user,
                "CakeBake - Password Reset",
                "Password reset verification",
                OtpPurpose.PasswordReset);
        }

        return Succeeded("If an account exists for this email, password reset instructions have been sent.");
    }

    public async Task<Result<MessageResponse>> ResetPasswordAsync(
        string emailAddress,
        string otp,
        string newPassword,
        string confirmPassword)
    {
        if (newPassword != confirmPassword)
        {
            return Result<MessageResponse>.Failure(new Error(
                "PasswordMismatch",
                "Passwords do not match.",
                ErrorType.Validation));
        }

        var user = await users.FindByEmailAsync(emailAddress);
        if (user is null)
        {
            return Result<MessageResponse>.Failure(new Error(
                "InvalidResetRequest",
                "Invalid reset request.",
                ErrorType.Validation));
        }

        if (IsOtpLocked(user.Id))
        {
            return OtpLockedFailure();
        }

        if (!await otpService.VerifyAndConsumeAsync(user.Id, otp, OtpPurpose.PasswordReset))
        {
            RecordOtpFailure(user.Id);
            return InvalidOtpFailure();
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var resetResult = await users.ResetPasswordAsync(user, token, newPassword);
        if (!resetResult.Succeeded)
        {
            return IdentityFailure("Password reset failed.", resetResult.Errors);
        }

        cache.Remove(AttemptsKey(user.Id));
        logger.LogInformation("Password reset completed, UserId {UserId}", user.Id);
        return Succeeded("Password has been reset successfully.");
    }

    private static Result<TokenResponse> LoginFailure() => Result<TokenResponse>.Failure(new Error(
        "InvalidCredentials",
        "Invalid email or password.",
        ErrorType.Unauthorized));

    private static Result<MessageResponse> Succeeded(string message) =>
        Result<MessageResponse>.Success(new MessageResponse(message));

    private static Result<MessageResponse> IdentityFailure(string message, IEnumerable<IdentityError> errors) =>
        Result<MessageResponse>.Failure(new Error(
            "IdentityOperationFailed",
            message,
            ErrorType.Validation,
            errors.Select(error => error.Description).ToArray()));

    private bool IsOtpLocked(string userId) =>
        cache.TryGetValue(AttemptsKey(userId), out int attempts) && attempts >= MaxOtpAttempts;

    private void RecordOtpFailure(string userId)
    {
        cache.TryGetValue(AttemptsKey(userId), out int attempts);
        var updatedAttempts = attempts + 1;
        cache.Set(AttemptsKey(userId), updatedAttempts, OtpLockDuration);
        if (updatedAttempts == MaxOtpAttempts)
        {
            logger.LogWarning("OTP attempts locked out for UserId {UserId}", userId);
        }
    }

    private static Result<MessageResponse> OtpLockedFailure() =>
        Result<MessageResponse>.Failure(new Error(
            "OtpAttemptsLocked",
            "Too many failed attempts. Please try again in 15 minutes.",
            ErrorType.TooManyRequests));

    private static Result<MessageResponse> InvalidOtpFailure() =>
        Result<MessageResponse>.Failure(new Error(
            "InvalidOrExpiredOtp",
            "Invalid or expired verification code.",
            ErrorType.Validation));

    private async Task SendOtpAsync(ApplicationUser user, string subject, string heading, OtpPurpose purpose)
    {
        var result = await otpService.IssueAsync(user.Id, purpose);
        if (!result.Issued)
        {
            return;
        }

        await email.SendEmailAsync(
            user.Email!,
            subject,
            $"<h2>{heading}</h2><p>Your verification code is:</p><h1>{result.Code}</h1><p>This code expires in 10 minutes.</p>",
            user.Id,
            purpose);
    }

    private static string AttemptsKey(string userId) => $"otp-attempts:{userId}";
}
