using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using CakeBake.Controllers;
using CakeBake.Models;
using CakeBake.Tests.TestSupport;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Tests.Integration;

public sealed class ContactAndValidationTests
{
    [Fact]
    public async Task AdminContactMessages_ReturnsPagedNewestFirstAndClampsPageSize()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var ids = await factory.WithDbAsync(async context =>
        {
            var sentAt = DateTime.UtcNow;
            var messages = Enumerable.Range(0, 3)
                .Select(index => new ContactMessage
                {
                    Name = $"Customer {index}",
                    Email = $"customer{index}@example.test",
                    Subject = $"Subject {index}",
                    Message = $"Message {index}",
                    SentAt = sentAt.AddMinutes(-index)
                })
                .ToArray();
            context.ContactMessages.AddRange(messages);
            await context.SaveChangesAsync();
            return messages.Select(message => message.Id).ToArray();
        });
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var response = await admin.GetAsync("/api/admin/contact-messages?page=2&pageSize=1");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var clampedResponse = await admin.GetAsync("/api/admin/contact-messages?page=1&pageSize=100");
        var clampedBody = await clampedResponse.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("totalCount").GetInt32().Should().Be(3);
        body.GetProperty("page").GetInt32().Should().Be(2);
        body.GetProperty("pageSize").GetInt32().Should().Be(1);
        body.GetProperty("items").EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("id").GetInt32().Should().Be(ids[1]);
        body.GetProperty("items")[0].GetProperty("name").GetString().Should().Be("Customer 1");
        body.GetProperty("items")[0].GetProperty("sentAt").GetDateTime().Should().BeCloseTo(DateTime.UtcNow.AddMinutes(-1), TimeSpan.FromSeconds(5));
        clampedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        clampedBody.GetProperty("pageSize").GetInt32().Should().Be(50);
    }

    [Fact]
    public async Task AdminContactMessages_DeleteReturnsNoContentOrNotFoundMessage()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var id = await factory.WithDbAsync(async context =>
        {
            var message = new ContactMessage
            {
                Name = "Customer",
                Email = "customer@example.test",
                Subject = "Question",
                Message = "Please contact me."
            };
            context.ContactMessages.Add(message);
            await context.SaveChangesAsync();
            return message.Id;
        });
        using var admin = await factory.CreateAdminClientAsync();

        // Act
        var deleted = await admin.DeleteAsync($"/api/admin/contact-messages/{id}");
        var missing = await admin.DeleteAsync("/api/admin/contact-messages/2147483647");
        var missingBody = await missing.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        deleted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        missingBody.GetProperty("message").GetString().Should().Be("Contact message not found.");
        (await factory.WithDbAsync(context => Task.FromResult(context.ContactMessages.Count()))).Should().Be(0);
    }

    [Fact]
    public async Task SubmittedContactMessage_AppearsInAdminList()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var client = factory.CreateClient();

        // Act
        var submitted = await client.PostAsJsonAsync("/api/contact", new
        {
            name = "Customer Name",
            email = "customer@example.test",
            phone = "1234567890",
            subject = "Order question",
            message = "I have a question about my order."
        });
        using var admin = await factory.CreateAdminClientAsync();
        var listed = await admin.GetAsync("/api/admin/contact-messages");
        var body = await listed.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        submitted.StatusCode.Should().Be(HttpStatusCode.OK);
        listed.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("totalCount").GetInt32().Should().Be(1);
        body.GetProperty("items")[0].GetProperty("name").GetString().Should().Be("Customer Name");
        body.GetProperty("items")[0].GetProperty("message").GetString().Should().Be("I have a question about my order.");
    }

    [Fact]
    public async Task InvalidRequestContracts_ReturnAutomaticValidationProblemWithMessage()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        using var anonymous = factory.CreateClient();
        using var customer = await factory.CreateCustomerClientAsync();

        // Act
        var responses = new[]
        {
            await anonymous.PostAsJsonAsync("/api/auth/login", new { email = "not-an-email", password = "ValidPass1" }),
            await anonymous.PostAsJsonAsync("/api/auth/register", new { fullName = "Customer", email = "not-an-email", password = "ValidPass1", confirmPassword = "ValidPass1" }),
            await anonymous.PostAsJsonAsync("/api/auth/verify-otp", new { email = "customer@example.test", otp = "12A456" }),
            await anonymous.PostAsJsonAsync("/api/auth/verify-otp", new { email = "customer@example.test", otp = "12345" }),
            await anonymous.PostAsJsonAsync("/api/auth/forgot-password", new { email = "not-an-email" }),
            await anonymous.PostAsJsonAsync("/api/auth/reset-password", new { email = "customer@example.test", otp = "12345", newPassword = "ValidPass1", confirmPassword = "ValidPass1" }),
            await customer.PostAsJsonAsync("/api/cart/items", new { productId = 0, quantity = 1 }),
            await customer.PutAsJsonAsync("/api/cart/items", new { productId = 0, quantity = 1 }),
            await customer.PatchAsJsonAsync("/api/cart/items/quantity", new { productId = 0, change = 1 }),
            await customer.PostAsJsonAsync("/api/orders", new { deliveryAddress = new string('a', 251), phoneNumber = "01012345678" }),
            await customer.PostAsJsonAsync("/api/orders", new { deliveryAddress = "1 Test Street", phoneNumber = "01012345678", notes = new string('a', 501) }),
            await customer.PostAsJsonAsync("/api/orders", new { deliveryAddress = "1 Test Street", phoneNumber = new string('1', 41) }),
            await anonymous.PostAsJsonAsync("/api/contact", new { name = "Customer", email = "customer@example.test", subject = "Question", message = new string('a', 2001) }),
            await anonymous.PostAsJsonAsync("/api/contact", new { name = "Customer", email = "customer@example.test", phone = new string('1', 31), subject = "Question", message = "Message" })
        };

        // Assert
        foreach (var response in responses)
        {
            using (response)
            {
                await AssertValidationProblemAsync(response);
            }
        }
    }

    [Fact]
    public async Task ManualValidationProblem_IncludesFirstValidationErrorMessage()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory(suppressAutomaticModelStateValidation: true);
        using var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/contact", new
        {
            name = "Customer",
            email = "customer@example.test",
            subject = "Question",
            message = new string('a', 2001)
        });

        // Assert
        await AssertValidationProblemAsync(response);
    }

    [Fact]
    public async Task PlaceOrder_AcceptsDeliveryAddressAtMaximumLength()
    {
        // Arrange
        using var factory = new CakeBakeApiFactory();
        var user = await factory.SeedCustomerAsync("max-address@example.test");
        await factory.WithDbAsync(async context =>
        {
            var category = TestData.Category();
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            var product = TestData.Product(category.Id, stock: 3, available: true);
            context.Products.Add(product);
            await context.SaveChangesAsync();
            context.Carts.Add(TestData.Cart(user.Id, TestData.CartItem(product.Id, 1)));
            await context.SaveChangesAsync();
            return true;
        });
        using var customer = factory.CreateAuthorizedClient(user, CakeBake.Constants.Roles.Customer);

        // Act
        var response = await customer.PostAsJsonAsync("/api/orders", new
        {
            deliveryAddress = new string('a', 250),
            phoneNumber = "01012345678"
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await factory.WithDbAsync(context => Task.FromResult(context.Orders.Single().DeliveryAddress)))
            .Should().HaveLength(250);
    }

    [Fact]
    public void MultipartUploadActions_RetainFiveMegabyteRequestLimit()
    {
        var uploadActions = new[]
        {
            (typeof(ProductsController), "Create"),
            (typeof(ProductsController), "Update"),
            (typeof(ProfileController), "Update"),
            (typeof(AdminController), "UpdateSettings")
        };

        foreach (var (controller, actionName) in uploadActions)
        {
            var limit = controller.GetMethod(actionName)?.GetCustomAttributesData()
                .SingleOrDefault(attribute => attribute.AttributeType == typeof(RequestSizeLimitAttribute));
            limit.Should().NotBeNull();
            limit!.ConstructorArguments[0].Value.Should().Be(5L * 1024 * 1024);
        }
    }

    private static async Task AssertValidationProblemAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("title").GetString().Should().NotBeNullOrWhiteSpace();
        body.GetProperty("status").GetInt32().Should().Be(400);
        var firstError = body.GetProperty("errors").EnumerateObject()
            .SelectMany(field => field.Value.EnumerateArray())
            .Select(error => error.GetString())
            .First();
        body.GetProperty("message").GetString().Should().Be(firstError);
    }
}
