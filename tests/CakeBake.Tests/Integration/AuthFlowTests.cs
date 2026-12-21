using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.Tests.TestSupport;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CakeBake.Tests.Integration;

public sealed class AuthFlowTests
{
    [Fact]
    public async Task Login_ReturnsGenericFailureForWrongPasswordAndVerificationFailureForCorrectPassword_WhenEmailIsUnverified()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        const string email = "unverified-login@example.test";
        await factory.SeedCustomerAsync(email, emailConfirmed: false);
        using var client = factory.CreateClient();

        // Act
        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-password" });
        var wrongBody = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>();
        var correctPassword = await client.PostAsJsonAsync("/api/auth/login", new { email, password = CakeBakeApiFactory.CustomerPassword });
        var correctBody = await correctPassword.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        wrongBody.GetProperty("message").GetString().Should().Be("Invalid email or password.");
        correctPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        correctBody.GetProperty("message").GetString().Should().Be("Please verify your email before signing in.");
    }

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 336)]
    public async Task Login_ReturnsJwtWithRoleAndExpectedExpiry_WhenCredentialsAreValid(bool rememberMe, int expectedHours)
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        const string email = "token-login@example.test";
        var user = await factory.SeedCustomerAsync(email);
        using var client = factory.CreateClient();
        var beforeLogin = DateTime.UtcNow;

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = CakeBakeApiFactory.CustomerPassword,
            rememberMe
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = new JwtSecurityTokenHandler().ReadJwtToken(body.GetProperty("accessToken").GetString());
        var expiresAt = body.GetProperty("expiresAt").GetDateTime();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        token.Claims.Should().Contain(claim => claim.Type == ClaimTypes.NameIdentifier && claim.Value == user.Id);
        token.Claims.Should().Contain(claim => claim.Type == ClaimTypes.Role && claim.Value == CakeBake.Constants.Roles.Customer);
        token.Claims.Should().Contain(claim => claim.Type == CakeBake.Constants.JwtClaimTypes.SecurityStamp && claim.Value == user.SecurityStamp);
        expiresAt.Should().BeCloseTo(beforeLogin.AddHours(expectedHours), TimeSpan.FromMinutes(1));
        token.ValidTo.Should().BeCloseTo(expiresAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Login_IncrementsFailuresAndRejectsCorrectPasswordDuringLockout_WhenFivePasswordsAreWrong()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        const string email = "locked-login@example.test";
        var user = await factory.SeedCustomerAsync(email);
        using var client = factory.CreateClient();

        // Act
        var firstFailure = await SendFailedLoginAsync(client, email);
        var failureCountAfterFirstAttempt = await factory.WithDbAsync(context => Task.FromResult(context.Users.Single(x => x.Id == user.Id).AccessFailedCount));
        await SendFailedLoginsAsync(client, email, 4);
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = CakeBakeApiFactory.CustomerPassword
        });

        // Assert
        firstFailure.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        failureCountAfterFirstAttempt.Should().Be(1);
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task VerifyOtp_ReturnsTooManyRequests_WhenWrongCodeAttemptsReachLimit()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        const string email = "otp-lock@example.test";
        await factory.SeedCustomerAsync(email, emailConfirmed: false);
        using var client = factory.CreateClient();
        await SendWrongOtpAttemptsAsync(client, email, 5);

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/verify-otp", new { email, otp = "000000" });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task ResetPassword_RejectsVerificationCode_WhenPurposeIsNotPasswordReset()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        const string email = "wrong-purpose-reset@example.test";
        var user = await factory.SeedCustomerAsync(email, emailConfirmed: false);
        var otp = await IssueOtpAsync(factory, user.Id, OtpPurpose.EmailVerification);
        using var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            otp = otp.Code,
            newPassword = "ChangedPassword123!",
            confirmPassword = "ChangedPassword123!"
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("message").GetString().Should().Be("Invalid or expired verification code.");
    }

    [Fact]
    public async Task ResetPassword_ChangesPassword_WhenPasswordResetCodeIsValid()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        const string email = "valid-reset@example.test";
        var user = await factory.SeedCustomerAsync(email);
        var otp = await IssueOtpAsync(factory, user.Id, OtpPurpose.PasswordReset);
        using var client = factory.CreateClient();

        // Act
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            otp = otp.Code,
            newPassword = "ChangedPassword123!",
            confirmPassword = "ChangedPassword123!"
        });
        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "ChangedPassword123!"
        });

        // Assert
        reset.StatusCode.Should().Be(HttpStatusCode.OK);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResendOtp_ReturnsIdenticalResponseAndSendsEmailOnlyForExistingUnverifiedAccount_WhenEmailIsUnknownOrVerified()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        await factory.SeedCustomerAsync("resend-existing@example.test", emailConfirmed: false);
        await factory.SeedCustomerAsync("resend-verified@example.test");
        using var client = factory.CreateClient();
        var existing = await client.PostAsJsonAsync("/api/auth/resend-otp", new { email = "resend-existing@example.test" });
        var existingBody = await existing.Content.ReadAsStringAsync();

        // Act
        var cooldown = await client.PostAsJsonAsync("/api/auth/resend-otp", new { email = "resend-existing@example.test" });
        var verified = await client.PostAsJsonAsync("/api/auth/resend-otp", new { email = "resend-verified@example.test" });
        var unknown = await client.PostAsJsonAsync("/api/auth/resend-otp", new { email = "resend-unknown@example.test" });
        var cooldownBody = await cooldown.Content.ReadAsStringAsync();
        var verifiedBody = await verified.Content.ReadAsStringAsync();
        var unknownBody = await unknown.Content.ReadAsStringAsync();

        // Assert
        existing.StatusCode.Should().Be(HttpStatusCode.OK);
        cooldown.StatusCode.Should().Be(HttpStatusCode.OK);
        verified.StatusCode.Should().Be(HttpStatusCode.OK);
        unknown.StatusCode.Should().Be(HttpStatusCode.OK);
        cooldownBody.Should().Be(existingBody);
        verifiedBody.Should().Be(existingBody);
        unknownBody.Should().Be(existingBody);
        factory.Email.Sent.Should().ContainSingle(email => email.To == "resend-existing@example.test");
    }

    private static Task<HttpResponseMessage> SendFailedLoginAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password = "incorrect-password" });

    private static async Task SendFailedLoginsAsync(HttpClient client, string email, int attempts)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new { email, password = "incorrect-password" });
        }
    }

    private static async Task SendWrongOtpAttemptsAsync(HttpClient client, string email, int attempts)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/verify-otp", new { email, otp = "000000" });
        }
    }

    private static Task<CakeBake.Interfaces.OtpIssueResult> IssueOtpAsync(CakeBakeApiFactory factory, string userId, OtpPurpose purpose) =>
        factory.WithServiceAsync<IOtpService, CakeBake.Interfaces.OtpIssueResult>(service => service.IssueAsync(userId, purpose));
}
