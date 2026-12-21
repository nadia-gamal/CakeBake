using System.Globalization;
using System.Text;
using System.Threading.RateLimiting;
using CakeBake.Api.ExceptionHandling;
using CakeBake.Api.Middleware;
using CakeBake.Configurations;
using CakeBake.Api.Security;
using CakeBake.Contracts;
using CakeBake.Data;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.Seed;
using CakeBake.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddMemoryCache();
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<ApplicationDbContext>("database");
    builder.Services.AddProblemDetails(options =>
    {
        options.CustomizeProblemDetails = context =>
        {
            if (context.ProblemDetails is ValidationProblemDetails validationProblem)
            {
                var firstError = validationProblem.Errors.Values
                    .SelectMany(messages => messages)
                    .FirstOrDefault();
                if (firstError is not null)
                {
                    validationProblem.Extensions["message"] = firstError;
                }
            }
        };
    });
    var maxRequestBodyBytes = builder.Configuration.GetValue("RequestLimits:MaxJsonBodyBytes", 1_048_576);
    builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxRequestBodyBytes);
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

    var jwt = builder.Configuration.GetSection("Jwt");
    var key = jwt["Key"];
    if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
    {
        throw new InvalidOperationException("Configure Jwt:Key with a random secret of at least 32 characters using user-secrets or environment variables.");
    }

    var otpHmacKey = builder.Configuration["Otp:HmacKey"];
    if (string.IsNullOrWhiteSpace(otpHmacKey) || otpHmacKey.Length < 32)
    {
        throw new InvalidOperationException("Configure Otp:HmacKey with a random secret of at least 32 characters using user-secrets or environment variables.");
    }

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwt["Issuer"],
                ValidAudience = jwt["Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ClockSkew = TimeSpan.FromSeconds(30)
            };
            options.Events = new JwtBearerEvents { OnTokenValidated = JwtUserValidator.ValidateAsync };
        });
    builder.Services.AddAuthorization();
    builder.Services.AddCors(options => options.AddPolicy("CakeBakeFrontend", policy =>
        policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? new[] { "http://localhost:4200" })
            .AllowAnyHeader()
            .AllowAnyMethod()));

    var rateLimitSettings = builder.Configuration.GetSection("RateLimiting").Get<RateLimitSettings>()
        ?? throw new InvalidOperationException("Configure the RateLimiting settings.");
    builder.Services.Configure<RateLimitSettings>(builder.Configuration.GetSection("RateLimiting"));
    RateLimitPartition<string> PartitionByIp(HttpContext context, RateLimitPolicySettings policy) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = policy.PermitLimit,
                Window = TimeSpan.FromMinutes(policy.WindowMinutes),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            }

            await context.HttpContext.Response.WriteAsJsonAsync(
                new MessageResponse("Too many requests. Please try again later."),
                cancellationToken);
        };
        options.AddPolicy(rateLimitSettings.AuthLogin.PolicyName, context => PartitionByIp(context, rateLimitSettings.AuthLogin));
        options.AddPolicy(rateLimitSettings.OtpSend.PolicyName, context => PartitionByIp(context, rateLimitSettings.OtpSend));
        options.AddPolicy(rateLimitSettings.OtpVerify.PolicyName, context => PartitionByIp(context, rateLimitSettings.OtpVerify));
        options.AddPolicy(rateLimitSettings.Contact.PolicyName, context => PartitionByIp(context, rateLimitSettings.Contact));
    });

    builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
    builder.Services.Configure<CloudinarySettings>(builder.Configuration.GetSection("CloudinarySettings"));
    builder.Services.Configure<OtpSettings>(builder.Configuration.GetSection("Otp"));
    builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
    builder.Services.Configure<ImageUploadSettings>(builder.Configuration.GetSection("ImageUpload"));
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
    builder.Services.AddScoped<IAdminService, AdminService>();
    builder.Services.AddScoped<IStorefrontService, StorefrontService>();
    builder.Services.AddScoped<ICategoryService, CategoryService>();
    builder.Services.AddScoped<IProductService, ProductService>();
    builder.Services.AddScoped<IEmailService, EmailService>();
    builder.Services.AddScoped<IOtpService, OtpService>();
    builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();
    builder.Services.AddScoped<ISettingsService, SettingsService>();
    builder.Services.AddScoped<ICartService, CartService>();
    builder.Services.AddScoped<IOrderService, OrderService>();
    builder.Services.AddScoped<ICustomerService, CustomerService>();
    builder.Services.AddScoped<IContactService, ContactService>();

    var app = builder.Build();
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseExceptionHandler();
    app.UseSerilogRequestLogging(options =>
    {
        options.GetLevel = (context, _, exception) =>
        {
            if (context.Request.Path.Equals("/health", StringComparison.OrdinalIgnoreCase))
            {
                return LogEventLevel.Verbose;
            }

            if (exception != null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
            {
                return LogEventLevel.Error;
            }

            return context.Response.StatusCode >= StatusCodes.Status400BadRequest
                ? LogEventLevel.Warning
                : LogEventLevel.Information;
        };
    });
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseCors("CakeBakeFrontend");
    // If deployed behind a reverse proxy, configure UseForwardedHeaders or every request shares the proxy IP.
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (context, report) =>
        {
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new { status = report.Status.ToString() });
        }
    })
        .AllowAnonymous()
        .DisableRateLimiting();

    using (var scope = app.Services.CreateScope())
    {
        var services = scope.ServiceProvider;
        await DbInitializer.SeedRolesAsync(services.GetRequiredService<RoleManager<IdentityRole>>());
        await DbInitializer.SeedAdminAsync(
            services.GetRequiredService<UserManager<ApplicationUser>>(),
            app.Configuration["AdminSettings:Password"]);
    }

    await app.RunAsync();
}
catch (Exception exception)
{
    Log.Fatal(exception, "CakeBake API terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }

