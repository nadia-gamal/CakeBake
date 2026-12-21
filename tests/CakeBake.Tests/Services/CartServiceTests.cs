using CakeBake.Enums;
using CakeBake.Models;
using CakeBake.Services;
using CakeBake.Tests.TestSupport;
using CakeBake.ViewModels.Cart;
using CakeBake.ViewModels.Checkout;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CakeBake.Tests.Services;

public class CartServiceTests
{
    private static CartService Service(TestDbFactory database) => new(database.Context, NullLogger<CartService>.Instance);

    [Fact]
    public async Task AddToCartAsync_CapsNewLineAtStock_WhenRequestedQuantityExceedsStock()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 3);

        // Act
        var result = await Service(database).AddToCartAsync(user.Id, product.Id, 9);

        // Assert
        result.Outcome.Should().Be(AddToCartOutcome.AdjustedToStock);
        result.Quantity.Should().Be(3);
        (await database.Context.CartItems.SingleAsync()).Quantity.Should().Be(3);
    }

    [Fact]
    public async Task AddToCartAsync_CapsExistingLineAtStock_WhenAdditionalQuantityExceedsStock()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 4);
        await Service(database).AddToCartAsync(user.Id, product.Id, 3);

        // Act
        var result = await Service(database).AddToCartAsync(user.Id, product.Id, 3);

        // Assert
        result.Outcome.Should().Be(AddToCartOutcome.AdjustedToStock);
        result.Quantity.Should().Be(4);
        (await database.Context.CartItems.SingleAsync()).Quantity.Should().Be(4);
    }

    [Theory]
    [InlineData(0, true, AddToCartOutcome.OutOfStock)]
    [InlineData(5, false, AddToCartOutcome.ProductUnavailable)]
    public async Task AddToCartAsync_DoesNotCreateLine_WhenProductCannotBePurchased(int stock, bool available, AddToCartOutcome expected)
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock, available);

        // Act
        var result = await Service(database).AddToCartAsync(user.Id, product.Id, 1);

        // Assert
        result.Outcome.Should().Be(expected);
        (await database.Context.CartItems.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UpdateQuantityAsync_CapsAtStock_WhenRequestedQuantityIsTooLarge()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 4);
        await Service(database).AddToCartAsync(user.Id, product.Id, 1);

        // Act
        var result = await Service(database).UpdateQuantityAsync(user.Id, product.Id, 10);

        // Assert
        result.Outcome.Should().Be(UpdateCartOutcome.AdjustedToStock);
        result.Quantity.Should().Be(4);
    }

    [Fact]
    public async Task UpdateQuantityAsync_RemovesLine_WhenQuantityIsZero()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database);
        await Service(database).AddToCartAsync(user.Id, product.Id, 1);

        // Act
        var result = await Service(database).UpdateQuantityAsync(user.Id, product.Id, 0);

        // Assert
        result.Outcome.Should().Be(UpdateCartOutcome.Removed);
        (await database.Context.CartItems.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ChangeQuantityAsync_ClampsAtAvailableStock_WhenChangeWouldOverflowInt()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 100);
        await Service(database).AddToCartAsync(user.Id, product.Id, 1);

        // Act
        var quantity = await Service(database).ChangeQuantityAsync(user.Id, product.Id, int.MaxValue);

        // Assert
        quantity.Should().Be(100);
        (await database.Context.CartItems.SingleAsync()).Quantity.Should().Be(100);
    }

    [Fact]
    public async Task GetCartAsync_UsesCurrentPriceAndMatchesCheckoutTotal_WhenPriceChanges()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 5, price: 10m);
        await Service(database).AddToCartAsync(user.Id, product.Id, 2);
        product.Price = 15m;
        await database.Context.SaveChangesAsync();

        // Act
        var cart = await Service(database).GetCartAsync(user.Id);
        var checkout = await Service(database).GetCheckoutAsync(user.Id);

        // Assert
        cart.Items.Single().UnitPrice.Should().Be(15m);
        cart.GrandTotal.Should().Be(30m);
        checkout.GrandTotal.Should().Be(cart.GrandTotal);
    }

    [Theory]
    [InlineData(1, true, true)]
    [InlineData(5, false, true)]
    [InlineData(5, true, false)]
    public async Task GetCartAsync_ReportsStockIssue_WhenStockOrAvailabilityIsInsufficient(int newStock, bool available, bool expected)
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 3);
        await Service(database).AddToCartAsync(user.Id, product.Id, 3);
        product.StockQuantity = newStock;
        product.IsAvailable = available;
        await database.Context.SaveChangesAsync();

        // Act
        var cart = await Service(database).GetCartAsync(user.Id);

        // Assert
        cart.Items.Single().HasStockIssue.Should().Be(expected);
    }

    [Fact]
    public async Task PlaceOrderAsync_CreatesPendingOrderAndDecrementsStock_WhenCartIsValid()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 3, price: 14m);
        await Service(database).AddToCartAsync(user.Id, product.Id, 2);
        product.Price = 20m;
        await database.Context.SaveChangesAsync();
        var request = new CheckoutViewModel { DeliveryAddress = "1 Test Street", PhoneNumber = "010 1234-5678" };

        // Act
        var result = await Service(database).PlaceOrderAsync(user.Id, request);

        // Assert
        result.Should().BeTrue();
        var order = await database.Context.Orders.Include(x => x.OrderItems).SingleAsync();
        order.Status.Should().Be(OrderStatus.Pending);
        order.PhoneNumber.Should().Be("01012345678");
        order.TotalPrice.Should().Be(40m);
        order.OrderDate.Should().BeCloseTo(DateTime.Now, TimeSpan.FromMinutes(1));
        (await database.Context.Products.Where(x => x.Id == product.Id).Select(x => x.StockQuantity).SingleAsync()).Should().Be(1);
        (await database.Context.CartItems.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task PlaceOrderAsync_FailsWithoutChanges_WhenAnyLineHasInsufficientStock()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        var category = TestData.Category();
        database.Context.Users.Add(user);
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var first = TestData.Product(category.Id, "First", stock: 5);
        var second = TestData.Product(category.Id, "Second", stock: 1);
        database.Context.Products.AddRange(first, second);
        await database.Context.SaveChangesAsync();
        var cart = TestData.Cart(user.Id,
            TestData.CartItem(first.Id, 2),
            TestData.CartItem(second.Id, 2));
        database.Context.Carts.Add(cart);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await Service(database).PlaceOrderAsync(user.Id, new CheckoutViewModel { DeliveryAddress = "x", PhoneNumber = "01012345678" });

        // Assert
        result.Should().BeFalse();
        (await database.Context.Products.OrderBy(x => x.Id).Select(x => x.StockQuantity).ToArrayAsync()).Should().Equal(5, 1);
        (await database.Context.CartItems.CountAsync()).Should().Be(2);
        (await database.Context.Orders.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task PlaceOrderAsync_Fails_WhenCartIsEmpty()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        database.Context.Users.Add(user);
        await database.Context.SaveChangesAsync();

        // Act
        var result = await Service(database).PlaceOrderAsync(user.Id, new CheckoutViewModel());

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task PlaceOrderAsync_MarksProductUnavailable_WhenLastUnitIsSold()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var (user, product) = await SeedProductAsync(database, stock: 1);
        await Service(database).AddToCartAsync(user.Id, product.Id, 1);

        // Act
        var result = await Service(database).PlaceOrderAsync(user.Id, new CheckoutViewModel { DeliveryAddress = "x", PhoneNumber = "01012345678" });

        // Assert
        result.Should().BeTrue();
        database.Context.ChangeTracker.Clear();
        var stored = await database.Context.Products.SingleAsync();
        stored.StockQuantity.Should().Be(0);
        stored.IsAvailable.Should().BeFalse();
    }

    private static async Task<(ApplicationUser User, Product Product)> SeedProductAsync(TestDbFactory database, int stock = 5, bool available = true, decimal price = 12.50m)
    {
        var user = TestData.User();
        database.Context.Users.Add(user);
        var category = TestData.Category();
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var product = TestData.Product(category.Id, stock: stock, price: price, available: available);
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        return (user, product);
    }
}
