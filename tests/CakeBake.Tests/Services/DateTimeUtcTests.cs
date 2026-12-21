using CakeBake.Tests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CakeBake.Tests.Services;

public class DateTimeUtcTests
{
    [Fact]
    public async Task SaveChanges_PreservesUtcKind_WhenDateTimeIsUtc()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        var date = DateTime.UtcNow;
        var order = TestData.Order(user.Id);
        order.OrderDate = date;
        database.Context.Orders.Add(order);

        // Act
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();
        var stored = await database.Context.Orders.SingleAsync();

        // Assert
        stored.OrderDate.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task SaveChanges_ConvertsLocalDateTimeToUtc_WhenDateTimeIsLocal()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        var date = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Local);
        var expected = date.ToUniversalTime();
        var order = TestData.Order(user.Id);
        order.OrderDate = date;
        database.Context.Orders.Add(order);

        // Act
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();
        var stored = await database.Context.Orders.SingleAsync();

        // Assert
        stored.OrderDate.Should().Be(expected);
        stored.OrderDate.Kind.Should().Be(DateTimeKind.Utc);
    }
}
