using CakeBake.Common;
using CakeBake.Data;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace CakeBake.Services;

public sealed class AdminService : IAdminService
{
    private readonly ApplicationDbContext context;

    public AdminService(ApplicationDbContext context)
    {
        this.context = context;
    }

    public async Task<DashboardResponse> GetDashboardAsync()
    {
        var productsCount = await context.Products.CountAsync();
        var categoriesCount = await context.Categories.CountAsync();
        var ordersCount = await context.Orders.CountAsync();
        var usersCount = await context.Users.CountAsync();
        var outOfStockCount = await context.Products.CountAsync(product => product.StockQuantity == 0);
        var pendingOrders = await context.Orders.CountAsync(order => order.Status == OrderStatus.Pending);

        return new DashboardResponse(
            productsCount,
            categoriesCount,
            ordersCount,
            usersCount,
            outOfStockCount,
            pendingOrders);
    }

    public async Task<List<CustomerResponse>> GetCustomersAsync()
    {
        return await context.Users
            .AsNoTracking()
            .Where(user => context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id
                && context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == "Customer")))
            .OrderBy(user => user.FullName)
            .Select(user => new CustomerResponse(
                user.Id,
                user.FullName,
                user.Email,
                user.ImageUrl,
                user.Orders.Count))
            .ToListAsync();
    }

    public async Task<List<NotificationResponse>> GetNotificationsAsync()
    {
        return await context.Orders
            .AsNoTracking()
            .OrderByDescending(order => order.OrderDate)
            .Take(20)
            .Select(order => new NotificationResponse(
                order.Id,
                order.ApplicationUser!.FullName,
                order.Status.ToString(),
                order.OrderDate))
            .ToListAsync();
    }

    public async Task<PagedContactMessagesResponse> GetContactMessagesAsync(int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var messages = context.ContactMessages.AsNoTracking();
        var totalCount = await messages.CountAsync();
        var skip = (int)Math.Min(((long)page - 1) * pageSize, int.MaxValue);
        var items = await messages
            .OrderByDescending(message => message.SentAt)
            .ThenByDescending(message => message.Id)
            .Skip(skip)
            .Take(pageSize)
            .Select(message => new ContactMessageResponse(
                message.Id,
                message.Name,
                message.Email,
                message.Phone,
                message.Subject,
                message.Message,
                message.SentAt))
            .ToListAsync();

        return new PagedContactMessagesResponse(items, totalCount, page, pageSize);
    }

    public async Task<Result> DeleteContactMessageAsync(int id)
    {
        var message = await context.ContactMessages.FindAsync(id);
        if (message is null)
        {
            return Result.Failure(new Error(
                "ContactMessageNotFound",
                "Contact message not found.",
                ErrorType.NotFound));
        }

        context.ContactMessages.Remove(message);
        await context.SaveChangesAsync();
        return Result.Success();
    }
}
