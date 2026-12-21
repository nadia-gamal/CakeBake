using CakeBake.Data;
using CakeBake.Enums;
using CakeBake.Services;
using CakeBake.Tests.TestSupport;
using CakeBake.ViewModels.Orders;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CakeBake.Tests.Services;

public class OrderServiceTests
{
    private static OrderService Service(TestDbFactory database) => new(database.Context, NullLogger<OrderService>.Instance);

    [Fact]
    public async Task UpdateStatusAsync_UpdatesStatus_WhenTransitionIsAllowed()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var order = TestData.Order(user.Id);
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await Service(database).UpdateStatusAsync(order.Id, OrderStatus.Preparing);

        // Assert
        result.Outcome.Should().Be(UpdateOrderStatusOutcome.Updated);
        database.Context.ChangeTracker.Clear();
        (await database.Context.Orders.SingleAsync()).Status.Should().Be(OrderStatus.Preparing);
    }

    [Fact]
    public async Task UpdateStatusAsync_LeavesOrderUnchanged_WhenTransitionIsInvalid()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var order = TestData.Order(user.Id, OrderStatus.Delivered);
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await Service(database).UpdateStatusAsync(order.Id, OrderStatus.Pending);

        // Assert
        result.Outcome.Should().Be(UpdateOrderStatusOutcome.InvalidTransition);
        (await database.Context.Orders.SingleAsync()).Status.Should().Be(OrderStatus.Delivered);
    }

    [Fact]
    public async Task UpdateStatusAsync_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        // Arrange
        await using var database = new TestDbFactory();

        // Act
        var result = await Service(database).UpdateStatusAsync(42, OrderStatus.Preparing);

        // Assert
        result.Outcome.Should().Be(UpdateOrderStatusOutcome.NotFound);
    }

    [Fact]
    public async Task UpdateStatusAsync_ReturnsConflict_WhenStatusChangesBeforeConditionalUpdate()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();
        var order = TestData.Order(user.Id);
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        var interceptor = new ConcurrentOrderStatusInterceptor(order.Id);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(database.Connection)
            .AddInterceptors(interceptor)
            .Options;
        await using var concurrentContext = new ApplicationDbContext(options);

        // Act
        var result = await new OrderService(concurrentContext, NullLogger<OrderService>.Instance)
            .UpdateStatusAsync(order.Id, OrderStatus.Preparing);

        // Assert
        result.Outcome.Should().Be(UpdateOrderStatusOutcome.Conflict);
        interceptor.WasApplied.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateStatusAsync_RestoresEachProductStockOnce_WhenOrderIsCancelledTwice()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        var category = TestData.Category();
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var productA = TestData.Product(category.Id, "A", stock: 2, available: false);
        var productB = TestData.Product(category.Id, "B", stock: 5, available: false);
        database.Context.Products.AddRange(productA, productB);
        await database.Context.SaveChangesAsync();
        var order = TestData.Order(user.Id, OrderStatus.Pending);
        order.OrderItems.Add(TestData.OrderItem(productA.Id, 2));
        order.OrderItems.Add(TestData.OrderItem(productB.Id, 1));
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();

        // Act
        var first = await Service(database).UpdateStatusAsync(order.Id, OrderStatus.Cancelled);
        var second = await Service(database).UpdateStatusAsync(order.Id, OrderStatus.Cancelled);

        // Assert
        first.Outcome.Should().Be(UpdateOrderStatusOutcome.Updated);
        second.Outcome.Should().Be(UpdateOrderStatusOutcome.InvalidTransition);
        database.Context.ChangeTracker.Clear();
        var products = await database.Context.Products.OrderBy(product => product.Id).ToListAsync();
        products.Select(product => product.StockQuantity).Should().Equal(4, 6);
        products.Should().OnlyContain(product => product.IsAvailable);
    }
}
