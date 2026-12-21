using CakeBake.Configurations;
using CakeBake.Contracts;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CakeBake.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register"), EnableRateLimiting(RateLimitPolicyNames.OtpSend)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var result = await auth.RegisterAsync(
            request.FullName,
            request.Email,
            request.Password,
            request.ConfirmPassword);
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }

    [HttpPost("login"), EnableRateLimiting(RateLimitPolicyNames.AuthLogin)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await auth.LoginAsync(request.Email, request.Password, request.RememberMe);
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }

    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var result = await auth.GetCurrentUserAsync(User.GetUserId());
        if (result.IsFailure)
        {
            return this.ToErrorResult(result.Error!);
        }

        return result.Value is null ? NotFound() : Ok(result.Value);
    }

    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var result = await auth.LogoutAsync(User.GetUserId());
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }

    [HttpPost("verify-otp"), EnableRateLimiting(RateLimitPolicyNames.OtpVerify)]
    public async Task<IActionResult> VerifyOtp(OtpRequest request)
    {
        var result = await auth.VerifyOtpAsync(request.Email, request.Otp);
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }

    [HttpPost("resend-otp"), EnableRateLimiting(RateLimitPolicyNames.OtpSend)]
    public async Task<IActionResult> ResendOtp(ForgotPasswordRequest request)
    {
        var result = await auth.ResendOtpAsync(request.Email);
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }

    [HttpPost("forgot-password"), EnableRateLimiting(RateLimitPolicyNames.OtpSend)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var result = await auth.ForgotPasswordAsync(request.Email);
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }

    [HttpPost("reset-password"), EnableRateLimiting(RateLimitPolicyNames.OtpVerify)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var result = await auth.ResetPasswordAsync(
            request.Email,
            request.Otp,
            request.NewPassword,
            request.ConfirmPassword);
        return result.IsSuccess ? Ok(result.Value) : this.ToErrorResult(result.Error!);
    }
}
