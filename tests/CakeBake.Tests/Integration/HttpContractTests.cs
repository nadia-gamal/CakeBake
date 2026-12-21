using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CakeBake.Enums;
using CakeBake.Models;
using CakeBake.Tests.TestSupport;
using FluentAssertions;

namespace CakeBake.Tests.Integration;

public sealed class HttpContractTests
{
    [Fact]
    public async Task OrderDetails_ReturnsSafeCustomerFields_WhenRequestedByAdmin()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("order-details@example.test");
        var orderId = await SeedOrderAsync(factory, user);
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var response = await admin.GetAsync($"/api/orders/{orderId}");
        var rawJson = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        rawJson.Should().Contain("customerName");
        rawJson.Should().Contain("customerEmail");
        rawJson.Should().Contain("items");
        rawJson.Should().Contain("allowedNextStatuses");
        rawJson.Should().NotContain("passwordHash");
        rawJson.Should().NotContain("securityStamp");
        rawJson.Should().NotContain("concurrencyStamp");
        rawJson.Should().NotContain("\"email\"");
        rawJson.Should().NotContain("normalizedEmail");
        rawJson.Should().NotContain("userName");
        rawJson.Should().NotContain("normalizedUserName");
        rawJson.Should().NotContain("emailConfirmed");
        rawJson.Should().NotContain("phoneNumberConfirmed");
        rawJson.Should().NotContain("twoFactorEnabled");
        rawJson.Should().NotContain("lockoutEnd");
        rawJson.Should().NotContain("lockoutEnabled");
        rawJson.Should().NotContain("accessFailedCount");
    }

    [Fact]
    public async Task PatchOrderStatus_ReturnsOk_WhenTransitionIsValid()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("status-valid@example.test");
        var orderId = await SeedOrderAsync(factory, user);
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var response = await admin.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Preparing" });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PatchOrderStatus_ReturnsConflict_WhenTransitionIsInvalid()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("status-invalid@example.test");
        var orderId = await SeedOrderAsync(factory, user);
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var response = await admin.PatchAsJsonAsync($"/api/orders/{orderId}/status", new { status = "Delivered" });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("{\"status\":\"Foo\"}")]
    [InlineData("{\"status\":99}")]
    public async Task PatchOrderStatus_ReturnsBadRequest_WhenStatusValueIsUndefined(string requestJson)
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var response = await admin.PatchAsync("/api/orders/123/status", new StringContent(requestJson, Encoding.UTF8, "application/json"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PatchOrderStatus_ReturnsNotFound_WhenOrderDoesNotExist()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var response = await admin.PatchAsJsonAsync("/api/orders/123/status", new { status = "Preparing" });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PlaceOrder_PreservesLeadingZeroPhone_WhenPhoneIsValid()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("phone-order@example.test");
        await SeedCartAsync(factory, user, stock: 3, available: true);
        using var customer = factory.CreateAuthorizedClient(user, CakeBake.Constants.Roles.Customer);

        // Act
        var placed = await customer.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = "1 Test Street",
            phoneNumber = "01012345678"
        });
        var mine = await customer.GetAsync("/api/orders/mine");
        var mineJson = await mine.Content.ReadAsStringAsync();
        var storedPhone = await factory.WithDbAsync(context => Task.FromResult(context.Orders.Single().PhoneNumber));

        // Assert
        placed.StatusCode.Should().Be(HttpStatusCode.OK);
        mine.StatusCode.Should().Be(HttpStatusCode.OK);
        mine.Headers.GetValues("X-Correlation-Id").Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();
        storedPhone.Should().Be("01012345678");
        mineJson.Should().Contain("\"phoneNumber\":\"01012345678\"");
        JsonDocument.Parse(mineJson).RootElement[0].GetProperty("orderDate").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task PlaceOrder_ReturnsBadRequestMessage_WhenPhoneIsInvalid()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var customer = await factory.CreateCustomerClientAsync();

        // Act
        var response = await customer.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = "1 Test Street",
            phoneNumber = "123"
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Headers.GetValues("X-Correlation-Id").Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();
        body.GetProperty("message").GetString().Should().Be("Please enter a valid phone number.");
    }

    [Fact]
    public async Task AddCartItem_ReturnsAdjustedQuantityMessage_WhenRequestedQuantityExceedsStock()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("cart-adjust@example.test");
        var productId = await SeedCartAsync(factory, user, stock: 2, available: true, createCart: false);
        using var customer = factory.CreateAuthorizedClient(user, CakeBake.Constants.Roles.Customer);

        // Act
        var response = await customer.PostAsJsonAsync("/api/cart/items", new { productId, quantity = 9 });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("message").GetString().Should().Be("Only 2 available. Quantity adjusted.");
    }

    [Fact]
    public async Task AddCartItem_ReturnsNotFound_WhenProductIsUnavailable()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("cart-unavailable@example.test");
        var productId = await SeedCartAsync(factory, user, stock: 2, available: false, createCart: false);
        using var customer = factory.CreateAuthorizedClient(user, CakeBake.Constants.Roles.Customer);

        // Act
        var response = await customer.PostAsJsonAsync("/api/cart/items", new { productId, quantity = 1 });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ChangeCartQuantity_ReturnsBadRequest_WhenChangeIsIntMaxValue()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("cart-overflow@example.test");
        var productId = await SeedCartAsync(factory, user, stock: 5, available: true);
        using var customer = factory.CreateAuthorizedClient(user, CakeBake.Constants.Roles.Customer);

        // Act
        var response = await customer.PatchAsJsonAsync("/api/cart/items/quantity", new { productId, change = int.MaxValue });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_ReturnsRateLimitedResponse_WhenThirdRequestExceedsConfiguredLimit()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory(loginLimit: 2);
        using var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/login", new { email = "missing@example.test", password = "bad" });
        await client.PostAsJsonAsync("/api/auth/login", new { email = "missing@example.test", password = "bad" });

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = "missing@example.test", password = "bad" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull();
        response.Headers.GetValues("X-Correlation-Id").Should().ContainSingle().Which.Should().NotBeNullOrWhiteSpace();
        body.GetProperty("message").GetString().Should().Be("Too many requests. Please try again later.");
    }

    [Fact]
    public async Task Login_ReturnsLockoutResponseAndRetryAfter_WhenPasswordFailuresReachLimit()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        await factory.SeedCustomerAsync("login-lockout@example.test");
        using var client = factory.CreateClient();
        await SendFailedLoginAsync(client, "login-lockout@example.test");
        await SendFailedLoginAsync(client, "login-lockout@example.test");
        await SendFailedLoginAsync(client, "login-lockout@example.test");
        await SendFailedLoginAsync(client, "login-lockout@example.test");

        // Act
        var response = await SendFailedLoginAsync(client, "login-lockout@example.test");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter.Should().NotBeNull();
    }

    [Fact]
    public async Task ForgotPassword_ReturnsSameResponseAndSendsEmailOnlyForExistingAccount_WhenEmailIsUnknown()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        await factory.SeedCustomerAsync("forgot-existing@example.test");
        using var client = factory.CreateClient();
        var existing = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "forgot-existing@example.test" });
        var existingBody = await existing.Content.ReadAsStringAsync();

        // Act
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "forgot-unknown@example.test" });
        var unknownBody = await unknown.Content.ReadAsStringAsync();

        // Assert
        existing.StatusCode.Should().Be(HttpStatusCode.OK);
        unknown.StatusCode.Should().Be(HttpStatusCode.OK);
        unknownBody.Should().Be(existingBody);
        factory.Email.Sent.Should().ContainSingle(email => email.To == "forgot-existing@example.test");
    }

    [Fact]
    public async Task UnexpectedException_ReturnsGenericMessageWithoutStackTrace_WhenFakeEmailServiceThrows()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        await factory.SeedCustomerAsync("email-failure@example.test");
        factory.Email.ThrowOnSend = true;
        using var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "email-failure@example.test" });
        var body = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        body.Should().Contain("An unexpected error occurred. Please try again later.");
        body.Should().Contain("correlationId");
        body.Should().NotContain("StackTrace");
        body.Should().NotContain("System.InvalidOperationException");
    }

    [Fact]
    public async Task UnexpectedException_PreservesCorrelationHeader_WhenFakeEmailServiceThrows()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        await factory.SeedCustomerAsync("correlation-failure@example.test");
        factory.Email.ThrowOnSend = true;
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "test-correlation-id");

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "correlation-failure@example.test" });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        var headerCorrelationId = response.Headers.GetValues("X-Correlation-Id").Should().ContainSingle().Which;
        headerCorrelationId.Should().Be("test-correlation-id");
        body.GetProperty("correlationId").GetString().Should().Be(headerCorrelationId);
    }

    [Fact]
    public async Task ImageUpload_ReturnsBadGateway_WhenCloudinaryFakeThrows()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        factory.Cloudinary.ThrowOnUpload = true;
        using var form = CreateProductForm("valid.png", "image/png", Convert.FromHexString("89504E470D0A1A0A"));

        // Act
        var response = await admin.PostAsync("/api/products", form);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
    }

    [Fact]
    public async Task ImageUpload_ReturnsBadRequest_WhenTextFileUsesJpegExtension()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        using var form = CreateProductForm("fake.jpg", "image/jpeg", Encoding.UTF8.GetBytes("not an image"));

        // Act
        var response = await admin.PostAsync("/api/products", form);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ImageUpload_CreatesProduct_WhenPngSignatureIsValid()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var admin = await factory.CreateAdminClientAsync();
        var categoryId = await factory.WithDbAsync(async context =>
        {
            var category = TestData.Category();
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            return category.Id;
        });
        using var form = CreateProductForm("valid.png", "image/png", Convert.FromHexString("89504E470D0A1A0A"), categoryId);

        // Act
        var response = await admin.PostAsync("/api/products", form);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await factory.WithDbAsync(context => Task.FromResult(context.Products.Count()))).Should().Be(1);
    }

    [Fact]
    public async Task Health_ReturnsHealthyWithoutRateLimit_WhenRequested()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory(loginLimit: 1);
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/health");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("status").GetString().Should().Be("Healthy");
    }

    private static async Task<int> SeedOrderAsync(CakeBakeApiFactory factory, ApplicationUser user)
    {
        return await factory.WithDbAsync(async context =>
        {
            var category = TestData.Category();
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            var product = TestData.Product(category.Id);
            context.Products.Add(product);
            await context.SaveChangesAsync();
            var order = TestData.Order(user.Id);
            order.OrderItems.Add(TestData.OrderItem(product.Id, 1));
            context.Orders.Add(order);
            await context.SaveChangesAsync();
            return order.Id;
        });
    }

    private static async Task<int> SeedCartAsync(CakeBakeApiFactory factory, ApplicationUser user, int stock, bool available, bool createCart = true)
    {
        return await factory.WithDbAsync(async context =>
        {
            var category = TestData.Category();
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            var product = TestData.Product(category.Id, stock: stock, available: available);
            context.Products.Add(product);
            await context.SaveChangesAsync();
            if (createCart)
            {
                context.Carts.Add(TestData.Cart(user.Id, TestData.CartItem(product.Id, 1)));
                await context.SaveChangesAsync();
            }

            return product.Id;
        });
    }

    private static Task<HttpResponseMessage> SendFailedLoginAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-password" });

    private static MultipartFormDataContent CreateProductForm(string fileName, string contentType, byte[] bytes, int categoryId = 1)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent("Upload Test Product"), "Name");
        form.Add(new StringContent("A complete upload test product description"), "Description");
        form.Add(new StringContent("10.50"), "Price");
        form.Add(new StringContent("5"), "StockQuantity");
        form.Add(new StringContent(categoryId.ToString()), "CategoryId");
        var image = new ByteArrayContent(bytes);
        image.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(image, "Image", fileName);
        return form;
    }
}
