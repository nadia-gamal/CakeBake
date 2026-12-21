using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CakeBake.Constants;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.Tests.TestSupport;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CakeBake.Tests.Integration;

public sealed class JwtRevocationAndSettingsTests
{
    [Fact]
    public async Task AuthorizedEndpoint_ReturnsOk_WhenTokenHasCurrentSecurityStamp()
    {
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("valid-stamp@example.test");
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer);

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ResetPassword_RevokesPreviouslyIssuedToken()
    {
        using var factory = new CakeBakeApiFactory();
        const string email = "reset-revokes@example.test";
        var user = await factory.SeedCustomerAsync(email);
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer);
        var otp = await IssuePasswordResetOtpAsync(factory, user.Id);
        using var anonymous = factory.CreateClient();

        var reset = await anonymous.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            otp = otp.Code,
            newPassword = "ChangedCustomerPassword456!",
            confirmPassword = "ChangedCustomerPassword456!"
        });
        var oldTokenRequest = await client.GetAsync("/api/auth/me");

        reset.StatusCode.Should().Be(HttpStatusCode.OK);
        oldTokenRequest.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CustomerPasswordChange_RevokesPreviouslyIssuedToken()
    {
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("profile-password-revokes@example.test");
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer);
        using var form = CreateProfileForm(
            "Test Customer",
            user.Email!,
            currentPassword: CakeBakeApiFactory.CustomerPassword,
            newPassword: "ChangedCustomerPassword456!");

        var change = await client.PutAsync("/api/profile", form);
        var oldTokenRequest = await client.GetAsync("/api/profile");

        change.StatusCode.Should().Be(HttpStatusCode.OK);
        oldTokenRequest.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_RevokesTokenAndAllowsFreshLogin()
    {
        using var factory = new CakeBakeApiFactory();
        const string email = "logout-revokes@example.test";
        var user = await factory.SeedCustomerAsync(email);
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer);
        using var anonymous = factory.CreateClient();

        var logout = await client.PostAsync("/api/auth/logout", content: null);
        var oldTokenRequest = await client.GetAsync("/api/auth/me");
        var freshLogin = await anonymous.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = CakeBakeApiFactory.CustomerPassword
        });

        logout.StatusCode.Should().Be(HttpStatusCode.OK);
        (await logout.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("message").GetString().Should().Be("Signed out. Remove the access token from the client.");
        oldTokenRequest.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        freshLogin.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task LockedOutUser_IsRejectedEvenWithPreviouslyIssuedToken()
    {
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("lockout-revokes@example.test");
        using        var client = factory.CreateAuthorizedClient(user, Roles.Customer);
        var lockout = await factory.WithServiceAsync<UserManager<ApplicationUser>, IdentityResult>(async manager =>
        {
            var persistedUser = await manager.FindByIdAsync(user.Id);
            return await manager.SetLockoutEndDateAsync(persistedUser!, DateTimeOffset.UtcNow.AddMinutes(10));
        });

        var response = await client.GetAsync("/api/auth/me");

        lockout.Succeeded.Should().BeTrue();
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeletedUser_IsRejectedForPreviouslyIssuedToken()
    {
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("deleted-user-token@example.test");
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer);
        await factory.WithDbAsync(async context =>
        {
            var persistedUser = context.Users.Single(candidate => candidate.Id == user.Id);
            context.Users.Remove(persistedUser);
            await context.SaveChangesAsync();
            return true;
        });

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TokenWithoutSecurityStamp_IsRejected()
    {
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("missing-stamp-token@example.test");
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer, includeSecurityStamp: false);

        var response = await client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEmailChange_RequiresCorrectPasswordBeforeUploadingOrChangingFields()
    {
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        var before = await GetAdminProfileAsync(factory);
        factory.Cloudinary.ThrowOnUpload = true;
        using var missingPasswordForm = CreateSettingsForm(
            "Changed Admin Name",
            "admin-new-email@example.test",
            includeImage: true);

        var missingPassword = await admin.PutAsync("/api/admin/settings", missingPasswordForm);
        var missingPasswordBody = await missingPassword.Content.ReadFromJsonAsync<JsonElement>();
        var afterMissingPassword = await GetAdminProfileAsync(factory);

        missingPassword.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        missingPasswordBody.GetProperty("message").GetString()
            .Should().Be("Current password is required to change your email.");
        afterMissingPassword.Should().BeEquivalentTo(before);

        using var wrongPasswordForm = CreateSettingsForm(
            "Changed Admin Name",
            "admin-new-email@example.test",
            currentPassword: "incorrect-password",
            includeImage: true);
        var wrongPassword = await admin.PutAsync("/api/admin/settings", wrongPasswordForm);
        var wrongPasswordBody = await wrongPassword.Content.ReadFromJsonAsync<JsonElement>();
        var afterWrongPassword = await GetAdminProfileAsync(factory);

        wrongPassword.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        wrongPasswordBody.GetProperty("message").GetString()
            .Should().Be("Current password is incorrect.");
        afterWrongPassword.Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task AdminEmailChange_WithCorrectPassword_ChangesEmailAndRevokesOldToken()
    {
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        using var form = CreateSettingsForm(
            "CakeBake Admin",
            "admin-changed-email@example.test",
            currentPassword: CakeBakeApiFactory.AdminPassword);

        var response = await admin.PutAsync("/api/admin/settings", form);
        var persistedEmail = await factory.WithDbAsync(context => Task.FromResult(
            context.Users.Single(user => user.Email == "admin-changed-email@example.test").Email));
        var oldTokenRequest = await admin.GetAsync("/api/admin/settings");
        using var anonymous = factory.CreateClient();
        var freshLogin = await anonymous.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin-changed-email@example.test",
            password = CakeBakeApiFactory.AdminPassword
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        persistedEmail.Should().Be("admin-changed-email@example.test");
        oldTokenRequest.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        freshLogin.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AdminNameAndImageChanges_DoNotRequirePassword()
    {
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        using var form = CreateSettingsForm("Updated Admin Name", "admin@cakebake.com", includeImage: true);

        var response = await admin.PutAsync("/api/admin/settings", form);
        var profile = await GetAdminProfileAsync(factory);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        profile.FullName.Should().Be("Updated Admin Name");
        profile.ImageUrl.Should().Be(factory.Cloudinary.Url);
    }

    [Fact]
    public async Task CustomerProfile_IgnoresSubmittedEmailChange()
    {
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("customer-email-readonly@example.test");
        using var client = factory.CreateAuthorizedClient(user, Roles.Customer);
        using var form = CreateProfileForm("Updated Customer Name", "attacker@example.test");

        var response = await client.PutAsync("/api/profile", form);
        var persistedEmail = await factory.WithDbAsync(context => Task.FromResult(
            context.Users.Single(candidate => candidate.Id == user.Id).Email));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        persistedEmail.Should().Be("customer-email-readonly@example.test");
    }

    private static Task<OtpIssueResult> IssuePasswordResetOtpAsync(CakeBakeApiFactory factory, string userId) =>
        factory.WithServiceAsync<IOtpService, OtpIssueResult>(
            service => service.IssueAsync(userId, OtpPurpose.PasswordReset));

    private static Task<(string FullName, string? Email, string? ImageUrl)> GetAdminProfileAsync(CakeBakeApiFactory factory) =>
        factory.WithDbAsync(context =>
        {
            var admin = context.Users.Single(user => user.Email == "admin@cakebake.com"
                || user.Email == "admin-new-email@example.test"
                || user.Email == "admin-changed-email@example.test");
            return Task.FromResult((admin.FullName, admin.Email, admin.ImageUrl));
        });

    private static MultipartFormDataContent CreateSettingsForm(
        string fullName,
        string email,
        string? currentPassword = null,
        bool includeImage = false)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(fullName), "FullName");
        form.Add(new StringContent(email), "Email");
        if (currentPassword is not null)
        {
            form.Add(new StringContent(currentPassword), "CurrentPassword");
        }

        if (includeImage)
        {
            AddPngImage(form);
        }

        return form;
    }

    private static MultipartFormDataContent CreateProfileForm(
        string fullName,
        string email,
        string? currentPassword = null,
        string? newPassword = null)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(fullName), "FullName");
        form.Add(new StringContent(email), "Email");
        if (currentPassword is not null)
        {
            form.Add(new StringContent(currentPassword), "CurrentPassword");
            form.Add(new StringContent(newPassword!), "NewPassword");
            form.Add(new StringContent(newPassword!), "ConfirmPassword");
        }

        return form;
    }

    private static void AddPngImage(MultipartFormDataContent form)
    {
        var image = new ByteArrayContent(Convert.FromHexString("89504E470D0A1A0A"));
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(image, "Image", "profile.png");
    }
}
