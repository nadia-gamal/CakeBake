using CakeBake.Exceptions;
using CakeBake.Services;
using CakeBake.Tests.TestSupport;
using CakeBake.ViewModels.Categories;
using CakeBake.ViewModels.Products;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CakeBake.Tests.Services;

public class ProductCategoryServiceTests
{
    [Theory]
    [InlineData(null, null, "Apple,Cake,Cookie")]
    [InlineData(1, null, "Apple,Cake")]
    [InlineData(null, true, "Apple,Cake")]
    [InlineData(1, true, "Apple,Cake")]
    [InlineData(2, false, "Cookie")]
    public async Task GetAllAsync_FiltersByCategoryAndAvailability_WhenFiltersAreSupplied(int? categoryId, bool? isAvailable, string expected)
    {
        // Arrange
        await using var database = new TestDbFactory();
        var cat1 = TestData.Category("Category one");
        var cat2 = TestData.Category("Category two");
        database.Context.Categories.AddRange(cat1, cat2);
        await database.Context.SaveChangesAsync();
        database.Context.Products.AddRange(
            TestData.Product(cat1.Id, "Apple", available: true),
            TestData.Product(cat1.Id, "Cake", available: true),
            TestData.Product(cat2.Id, "Cookie", available: false));
        await database.Context.SaveChangesAsync();
        var service = new ProductService(database.Context, new FakeCloudinaryService(), NullLogger<ProductService>.Instance);

        // Act
        var products = await service.GetAllAsync(categoryId, isAvailable);

        // Assert
        products.Select(product => product.Name).Should().Equal(expected.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateNameIgnoringCase_WhenNameAlreadyExists()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var category = TestData.Category();
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        database.Context.Products.Add(TestData.Product(category.Id, "Vanilla Cake"));
        await database.Context.SaveChangesAsync();
        var service = new ProductService(database.Context, new FakeCloudinaryService(), NullLogger<ProductService>.Instance);
        var model = new CreateProductViewModel { Name = " vanilla cake ", Description = "A second cake product", Price = 10m, StockQuantity = 1, CategoryId = category.Id };

        // Act
        var result = await service.CreateAsync(model);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("ProductNameConflict");
    }

    [Fact]
    public async Task DeleteAsync_ReturnsConflict_WhenProductHasOrderHistory()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var user = TestData.User();
        var category = TestData.Category();
        database.Context.Users.Add(user);
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var product = TestData.Product(category.Id);
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        var order = TestData.Order(user.Id);
        order.OrderItems.Add(TestData.OrderItem(product.Id, 1));
        database.Context.Orders.Add(order);
        await database.Context.SaveChangesAsync();
        database.Context.ChangeTracker.Clear();
        var service = new ProductService(database.Context, new FakeCloudinaryService(), NullLogger<ProductService>.Instance);

        // Act
        var result = await service.DeleteAsync(product.Id);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(CakeBake.Common.ErrorType.Conflict);
        (await database.Context.Products.AnyAsync(item => item.Id == product.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task UpdateAsync_LeavesOldImageUrlUnchanged_WhenUploadFails()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var category = TestData.Category();
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var product = TestData.Product(category.Id);
        product.ImageUrl = "https://images.example.test/old.jpg";
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        var cloudinary = new FakeCloudinaryService { ThrowOnUpload = true };
        var service = new ProductService(database.Context, cloudinary, NullLogger<ProductService>.Instance);
        var model = new EditProductViewModel { Id = product.Id, Name = product.Name, Description = product.Description, Price = product.Price, StockQuantity = product.StockQuantity, CategoryId = category.Id, Image = ImageFile() };

        // Act
        var action = () => service.UpdateAsync(model);

        // Assert
        await action.Should().ThrowAsync<ImageUploadFailedException>();
        (await database.Context.Products.AsNoTracking().SingleAsync()).ImageUrl.Should().Be("https://images.example.test/old.jpg");
    }

    [Fact]
    public async Task UpdateAsync_KeepsOldImageUrl_WhenNoImageIsSupplied()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var category = TestData.Category();
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var product = TestData.Product(category.Id);
        product.ImageUrl = "https://images.example.test/old.jpg";
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        var service = new ProductService(database.Context, new FakeCloudinaryService(), NullLogger<ProductService>.Instance);
        var model = new EditProductViewModel { Id = product.Id, Name = product.Name, Description = product.Description, Price = product.Price, StockQuantity = product.StockQuantity, CategoryId = category.Id };

        // Act
        var result = await service.UpdateAsync(model);

        // Assert
        result.IsSuccess.Should().BeTrue();
        (await database.Context.Products.AsNoTracking().SingleAsync()).ImageUrl.Should().Be("https://images.example.test/old.jpg");
    }

    [Fact]
    public async Task DeleteAsync_ReturnsConflict_WhenCategoryContainsProducts()
    {
        // Arrange
        await using var database = new TestDbFactory();
        var category = TestData.Category();
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        database.Context.Products.Add(TestData.Product(category.Id));
        await database.Context.SaveChangesAsync();
        var service = new CategoryService(database.Context);

        // Act
        var result = await service.DeleteAsync(category.Id);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(CakeBake.Common.ErrorType.Conflict);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateCategoryNameIgnoringCase_WhenNameAlreadyExists()
    {
        // Arrange
        await using var database = new TestDbFactory();
        database.Context.Categories.Add(TestData.Category("Cakes"));
        await database.Context.SaveChangesAsync();
        var service = new CategoryService(database.Context);

        // Act
        var result = await service.CreateAsync(new CreateCategoryViewModel { Name = "cakes" });

        // Assert
        result.IsFailure.Should().BeTrue();
    }

    private static IFormFile ImageFile()
    {
        var stream = new MemoryStream([0xFF, 0xD8, 0xFF]);
        return new FormFile(stream, 0, stream.Length, "Image", "image.jpg");
    }
}
