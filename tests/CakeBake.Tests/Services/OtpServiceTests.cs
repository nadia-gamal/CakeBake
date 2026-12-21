using CakeBake.Configurations;
using CakeBake.Enums;
using CakeBake.Models;
using CakeBake.Services;
using CakeBake.Tests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CakeBake.Tests.Services;

public class OtpServiceTests
{
    private static OtpService Service(TestDbFactory database) => new(
        database.Context,
        Options.Create(new OtpSettings { HmacKey = new string('k', 40) }),
        NullLogger<OtpService>.Instance);

    [Fact]
    public async Task IssueAsync_StoresOnlyHashedSixDigitCode_WhenIssueSucceeds()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var service = Service(database);

        // Act
        var result = await service.IssueAsync(user.Id, OtpPurpose.EmailVerification);
        var stored = await database.Context.OtpCodes.SingleAsync();

        // Assert
        result.Issued.Should().BeTrue();
        result.Code.Should().MatchRegex("^[0-9]{6}$");
        stored.CodeHash.Should().MatchRegex("^[0-9a-f]{64}$");
        stored.CodeHash.Should().NotBe(result.Code);
    }

    [Fact]
    public async Task IssueAsync_InvalidatesPriorCodeOnlyForSameUserAndPurpose_WhenCooldownHasElapsed()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var previous = new OtpCode
        {
            UserId = user.Id,
            Purpose = OtpPurpose.EmailVerification,
            CodeHash = new string('a', 64),
            ExpireAt = DateTime.UtcNow.AddMinutes(8)
        };
        var differentPurpose = new OtpCode
        {
            UserId = user.Id,
            Purpose = OtpPurpose.PasswordReset,
            CodeHash = new string('b', 64),
            ExpireAt = DateTime.UtcNow.AddMinutes(8)
        };
        database.Context.OtpCodes.AddRange(previous, differentPurpose);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await Service(database).IssueAsync(user.Id, OtpPurpose.EmailVerification);
        await database.Context.Entry(previous).ReloadAsync();
        await database.Context.Entry(differentPurpose).ReloadAsync();

        // Assert
        result.Issued.Should().BeTrue();
        previous.IsUsed.Should().BeTrue();
        differentPurpose.IsUsed.Should().BeFalse();
    }

    [Fact]
    public async Task IssueAsync_SkipsIssuing_WhenWithinSixtySecondCooldown()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var service = Service(database);

        // Act
        var first = await service.IssueAsync(user.Id, OtpPurpose.EmailVerification);
        var second = await service.IssueAsync(user.Id, OtpPurpose.EmailVerification);

        // Assert
        first.Issued.Should().BeTrue();
        second.Issued.Should().BeFalse();
        second.Code.Should().BeNull();
        (await database.Context.OtpCodes.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task VerifyAndConsumeAsync_SucceedsOnce_WhenCodeMatchesPurpose()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var service = Service(database);
        var issued = await service.IssueAsync(user.Id, OtpPurpose.EmailVerification);

        // Act
        var first = await service.VerifyAndConsumeAsync(user.Id, issued.Code!, OtpPurpose.EmailVerification);
        var second = await service.VerifyAndConsumeAsync(user.Id, issued.Code!, OtpPurpose.EmailVerification);

        // Assert
        first.Should().BeTrue();
        second.Should().BeFalse();
    }

    [Fact]
    public async Task VerifyAndConsumeAsync_RejectsWrongCode_WhenHashDoesNotMatch()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var service = Service(database);
        await service.IssueAsync(user.Id, OtpPurpose.EmailVerification);

        // Act
        var result = await service.VerifyAndConsumeAsync(user.Id, "000000", OtpPurpose.EmailVerification);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task VerifyAndConsumeAsync_RejectsExpiredCode_WhenExpiryIsInPast()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var service = Service(database);
        var issued = await service.IssueAsync(user.Id, OtpPurpose.EmailVerification);
        var code = await database.Context.OtpCodes.SingleAsync();
        code.ExpireAt = DateTime.UtcNow.AddMinutes(-1);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await service.VerifyAndConsumeAsync(user.Id, issued.Code!, OtpPurpose.EmailVerification);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData(OtpPurpose.EmailVerification, OtpPurpose.PasswordReset)]
    [InlineData(OtpPurpose.PasswordReset, OtpPurpose.EmailVerification)]
    public async Task VerifyAndConsumeAsync_RejectsCode_WhenPurposeDiffers(OtpPurpose issuedPurpose, OtpPurpose verifyPurpose)
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var issued = await Service(database).IssueAsync(user.Id, issuedPurpose);

        // Act
        var result = await Service(database).VerifyAndConsumeAsync(user.Id, issued.Code!, verifyPurpose);

        // Assert
        result.Should().BeFalse();
    }
}
