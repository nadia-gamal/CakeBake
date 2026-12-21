using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CakeBake.Constants;
using CakeBake.Data;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.Tests.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace CakeBake.Tests.Integration;

public sealed class CakeBakeApiFactory : WebApplicationFactory<Program>
{
    public const string JwtKey = "test-jwt-signing-key-with-at-least-sixty-four-characters-long!!!";
    public const string Issuer = "CakeBake.Tests";
    public const string Audience = "CakeBake.Tests.Client";
    public const string AdminPassword = "TestAdminPassword123!";
    public const string CustomerPassword = "TestCustomerPassword123!";
    private const string OtpHmacKey = "test-otp-hmac-key-with-more-than-thirty-two-characters";

    private static readonly object hostStartupLock = new();
    private readonly SqliteConnection connection;
    private readonly int loginLimit;
    private readonly bool suppressAutomaticModelStateValidation;

    public CakeBakeApiFactory(int loginLimit = 10000, bool suppressAutomaticModelStateValidation = false)
    {
        this.loginLimit = loginLimit;
        this.suppressAutomaticModelStateValidation = suppressAutomaticModelStateValidation;
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
    }

    public FakeEmailService Email { get; } = new();
    public FakeCloudinaryService Cloudinary { get; } = new();

    public new HttpClient CreateClient()
    {
        lock (hostStartupLock)
        {
            return base.CreateClient();
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Jwt:Issuer", Issuer);
        builder.UseSetting("Jwt:Audience", Audience);
        builder.UseSetting("Jwt:Key", JwtKey);
        builder.UseSetting("Otp:HmacKey", OtpHmacKey);
        builder.UseSetting("AdminSettings:Password", AdminPassword);
        builder.UseSetting("RateLimiting:AuthLogin:PolicyName", "auth-login");
        builder.UseSetting("RateLimiting:AuthLogin:PermitLimit", loginLimit.ToString());
        builder.UseSetting("RateLimiting:AuthLogin:WindowMinutes", "1");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.Sources.Clear();
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:Key"] = JwtKey,
            ["Otp:HmacKey"] = OtpHmacKey,
            ["ImageUpload:MaxFileSizeBytes"] = "2097152",
            ["ImageUpload:AllowedExtensions:0"] = ".jpg",
            ["ImageUpload:AllowedExtensions:1"] = ".jpeg",
            ["ImageUpload:AllowedExtensions:2"] = ".png",
            ["ImageUpload:AllowedExtensions:3"] = ".webp",
            ["RequestLimits:MaxJsonBodyBytes"] = "1048576",
            ["CloudinarySettings:CloudName"] = "test-cloud",
            ["CloudinarySettings:ApiKey"] = "test-key",
            ["CloudinarySettings:ApiSecret"] = "test-secret",
            ["Cors:Origins:0"] = "http://localhost:4200",
            ["AdminSettings:Password"] = AdminPassword,
            ["RateLimiting:AuthLogin:PolicyName"] = "auth-login",
            ["RateLimiting:AuthLogin:PermitLimit"] = loginLimit.ToString(),
            ["RateLimiting:AuthLogin:WindowMinutes"] = "1",
            ["RateLimiting:OtpSend:PolicyName"] = "otp-send",
            ["RateLimiting:OtpSend:PermitLimit"] = "10000",
            ["RateLimiting:OtpSend:WindowMinutes"] = "1",
            ["RateLimiting:OtpVerify:PolicyName"] = "otp-verify",
            ["RateLimiting:OtpVerify:PermitLimit"] = "10000",
            ["RateLimiting:OtpVerify:WindowMinutes"] = "1",
            ["RateLimiting:Contact:PolicyName"] = "contact",
            ["RateLimiting:Contact:PermitLimit"] = "10000",
            ["RateLimiting:Contact:WindowMinutes"] = "1"
            });
        });
        builder.ConfigureTestServices(services =>
        {
            if (suppressAutomaticModelStateValidation)
            {
                services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
            }

            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            foreach (var descriptor in services.Where(descriptor =>
                         descriptor.ServiceType.Name.Contains("DbContextOptionsConfiguration", StringComparison.Ordinal)
                         && descriptor.ServiceType.GenericTypeArguments.Contains(typeof(ApplicationDbContext))).ToArray())
            {
                services.Remove(descriptor);
            }

            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(Email);
            services.RemoveAll<ICloudinaryService>();
            services.AddSingleton<ICloudinaryService>(Cloudinary);

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;
            using var context = new ApplicationDbContext(options);
            context.Database.EnsureCreated();
        });
    }

    public async Task<HttpClient> CreateCustomerClientAsync()
    {
        var user = await SeedCustomerAsync($"customer-{Guid.NewGuid():N}@example.test");
        return CreateAuthorizedClient(user, Roles.Customer);
    }

    public async Task<ApplicationUser> SeedCustomerAsync(string email, bool emailConfirmed = true)
    {
        using var scope = CreateServiceScope();
        var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            Email = email,
            UserName = email,
            FullName = "Test Customer",
            EmailConfirmed = emailConfirmed,
            LockoutEnabled = true
        };
        var create = await users.CreateAsync(user, CustomerPassword);
        if (!create.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", create.Errors.Select(error => error.Description)));
        }

        var addRole = await users.AddToRoleAsync(user, Roles.Customer);
        if (!addRole.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", addRole.Errors.Select(error => error.Description)));
        }

        return user;
    }

    public async Task<HttpClient> CreateAdminClientAsync()
    {
        using var scope = CreateServiceScope();
        var users = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<ApplicationUser>>();
        var admin = await users.FindByEmailAsync("admin@cakebake.com")
            ?? throw new InvalidOperationException("The configured admin user was not seeded.");
        return CreateAuthorizedClient(admin, Roles.Admin);
    }

    public HttpClient CreateAuthorizedClient(ApplicationUser user, string role, bool includeSecurityStamp = true)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, role)
        };
        if (includeSecurityStamp)
        {
            claims.Add(new Claim(CakeBake.Constants.JwtClaimTypes.SecurityStamp, user.SecurityStamp!));
        }
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer",
            new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }

    public async Task<T> WithDbAsync<T>(Func<ApplicationDbContext, Task<T>> action)
    {
        using var scope = CreateServiceScope();
        return await action(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public async Task<TResult> WithServiceAsync<TService, TResult>(Func<TService, Task<TResult>> action)
        where TService : notnull
    {
        using var scope = CreateServiceScope();
        return await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private IServiceScope CreateServiceScope()
    {
        lock (hostStartupLock)
        {
            return Services.CreateScope();
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            connection.Dispose();
        }
    }
}
