using System.Net;
using System.Text;
using CakeBake.Models;
using CakeBake.Tests.TestSupport;
using FluentAssertions;

namespace CakeBake.Tests.Integration;

public sealed class AuthorizationMatrixTests
{
    public static TheoryData<string, string, HttpStatusCode> AdminRoutes => new()
    {
        { "GET", "/api/admin/dashboard", HttpStatusCode.OK },
        { "GET", "/api/admin/customers", HttpStatusCode.OK },
        { "GET", "/api/admin/notifications", HttpStatusCode.OK },
        { "GET", "/api/admin/contact-messages", HttpStatusCode.OK },
        { "DELETE", "/api/admin/contact-messages/2147483647", HttpStatusCode.NotFound },
        { "GET", "/api/admin/settings", HttpStatusCode.OK },
        { "PUT", "/api/admin/settings", HttpStatusCode.OK },
        { "GET", "/api/orders", HttpStatusCode.OK },
        { "GET", "/api/orders/1", HttpStatusCode.OK },
        { "PATCH", "/api/orders/1/status", HttpStatusCode.OK },
        { "POST", "/api/products", HttpStatusCode.OK },
        { "PUT", "/api/products/1", HttpStatusCode.OK },
        { "DELETE", "/api/products/1", HttpStatusCode.Conflict },
        { "POST", "/api/categories", HttpStatusCode.OK },
        { "PUT", "/api/categories/1", HttpStatusCode.OK },
        { "DELETE", "/api/categories/1", HttpStatusCode.Conflict }
    };

    public static TheoryData<string, string> AnonymousCustomerRoutes => new()
    {
        { "GET", "/api/cart" },
        { "GET", "/api/cart/count" },
        { "GET", "/api/orders/checkout" },
        { "GET", "/api/orders/mine" },
        { "POST", "/api/orders" },
        { "GET", "/api/profile" }
    };

    public static TheoryData<string, string, HttpStatusCode> CustomerRoutes => new()
    {
        { "GET", "/api/cart", HttpStatusCode.OK },
        { "GET", "/api/cart/count", HttpStatusCode.OK },
        { "GET", "/api/orders/checkout", HttpStatusCode.OK },
        { "GET", "/api/orders/mine", HttpStatusCode.OK },
        { "POST", "/api/orders", HttpStatusCode.Conflict },
        { "GET", "/api/profile", HttpStatusCode.OK }
    };

    [Theory]
    [MemberData(nameof(AdminRoutes))]
    public async Task AdminEndpoint_RequiresAdminRole_WhenCalledByAnonymousCustomerOrAdmin(string method, string path, HttpStatusCode adminExpected)
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("matrix-customer@example.test");
        await SeedAdminRouteDataAsync(factory, user);
        using var anonymous = factory.CreateClient();
        using var customer = factory.CreateAuthorizedClient(user, CakeBake.Constants.Roles.Customer);
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var anonymousResponse = await SendAsync(anonymous, method, path);
        var customerResponse = await SendAsync(customer, method, path);
        var adminResponse = await SendAsync(admin, method, path);

        // Assert
        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        customerResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        adminResponse.StatusCode.Should().Be(adminExpected);
    }

    [Theory]
    [MemberData(nameof(AnonymousCustomerRoutes))]
    public async Task CustomerEndpoint_RejectsAnonymousRequest_WhenAuthenticationIsMissing(string method, string path)
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await SendAsync(client, method, path);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(CustomerRoutes))]
    public async Task CustomerEndpoint_AllowsCustomerRequest_WhenCustomerIsAuthenticated(string method, string path, HttpStatusCode customerExpected)
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var client = await factory.CreateCustomerClientAsync();

        // Act
        var response = await SendAsync(client, method, path);

        // Assert
        response.StatusCode.Should().Be(customerExpected);
    }

    private static async Task SeedAdminRouteDataAsync(CakeBakeApiFactory factory, ApplicationUser customer)
    {
        await factory.WithDbAsync(async context =>
        {
            var category = TestData.Category();
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            var product = TestData.Product(category.Id);
            context.Products.Add(product);
            await context.SaveChangesAsync();
            var order = TestData.Order(customer.Id);
            order.OrderItems.Add(TestData.OrderItem(product.Id, 1));
            context.Orders.Add(order);
            await context.SaveChangesAsync();
            return true;
        });
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (path == "/api/products" || path == "/api/products/1")
        {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent("Test Product Updated"), "Name");
            form.Add(new StringContent("A complete test product description"), "Description");
            form.Add(new StringContent("12.50"), "Price");
            form.Add(new StringContent("5"), "StockQuantity");
            form.Add(new StringContent("1"), "CategoryId");
            if (method == "PUT")
            {
                form.Add(new StringContent("1"), "Id");
            }

            request.Content = form;
        }
        else if (path == "/api/admin/settings")
        {
            var form = new MultipartFormDataContent();
            form.Add(new StringContent("System Admin"), "FullName");
            form.Add(new StringContent("admin@cakebake.com"), "Email");
            request.Content = form;
        }
        else if (path == "/api/categories" || path == "/api/categories/1")
        {
            var payload = path.EndsWith("/1", StringComparison.Ordinal)
                ? "{\"id\":1,\"name\":\"Test Category Updated\"}"
                : "{\"name\":\"New Test Category\"}";
            request.Content = new StringContent(payload, Encoding.UTF8, "application/json");
        }
        else if (path == "/api/orders/1/status")
        {
            request.Content = new StringContent("{\"status\":\"Preparing\"}", Encoding.UTF8, "application/json");
        }
        else if (path == "/api/orders" && method == "POST")
        {
            request.Content = new StringContent("{\"deliveryAddress\":\"1 Test Street\",\"phoneNumber\":\"01012345678\"}", Encoding.UTF8, "application/json");
        }

        return client.SendAsync(request);
    }
}
