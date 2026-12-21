namespace CakeBake.Configurations;

public sealed class RateLimitSettings
{
    public RateLimitPolicySettings AuthLogin { get; set; } = new();
    public RateLimitPolicySettings OtpSend { get; set; } = new();
    public RateLimitPolicySettings OtpVerify { get; set; } = new();
    public RateLimitPolicySettings Contact { get; set; } = new();
}

public sealed class RateLimitPolicySettings
{
    public string PolicyName { get; set; } = string.Empty;
    public int PermitLimit { get; set; }
    public int WindowMinutes { get; set; }
}

public static class RateLimitPolicyNames
{
    public const string AuthLogin = "auth-login";
    public const string OtpSend = "otp-send";
    public const string OtpVerify = "otp-verify";
    public const string Contact = "contact";
}
