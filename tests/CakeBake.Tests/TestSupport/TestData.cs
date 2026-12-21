using CakeBake.Enums;
using CakeBake.Models;

namespace CakeBake.Tests.TestSupport;

public static class TestData
{
    public static ApplicationUser User(string email = "customer@example.test") => new()
    {
        Id = Guid.NewGuid().ToString("N"),
        UserName = email,
        Email = email,
        NormalizedEmail = email.ToUpperInvariant(),
        NormalizedUserName = email.ToUpperInvariant(),
        FullName = "Test Customer",
        EmailConfirmed = true
    };

    public static Category Category(string name = "Cakes") => new()
    {
        Name = name
    };

    public static Product Product(int categoryId, string name = "Cake", int stock = 5, decimal price = 12.50m, bool available = true) => new()
    {
        Name = name,
        Description = "A test product description",
        CategoryId = categoryId,
        StockQuantity = stock,
        Price = price,
        IsAvailable = available
    };

    public static Cart Cart(string userId, params CartItem[] items) => new()
    {
        ApplicationUserId = userId,
        CartItems = items.ToList()
    };

    public static CartItem CartItem(int productId, int quantity, decimal unitPrice = 12.50m) => new()
    {
        ProductId = productId,
        Quantity = quantity,
        UnitPrice = unitPrice
    };

    public static Order Order(string userId, OrderStatus status = OrderStatus.Pending) => new()
    {
        ApplicationUserId = userId,
        DeliveryAddress = "1 Test Street",
        PhoneNumber = "01012345678",
        Status = status,
        OrderDate = DateTime.UtcNow,
        TotalPrice = 25m
    };

    public static OrderItem OrderItem(int productId, int quantity, decimal unitPrice = 12.50m) => new()
    {
        ProductId = productId,
        Quantity = quantity,
        UnitPrice = unitPrice
    };
}
