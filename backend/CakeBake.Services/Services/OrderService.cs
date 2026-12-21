using CakeBake.Data;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.Services.Helpers;
using CakeBake.ViewModels.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CakeBake.Services
{
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<OrderService> _logger;

        public OrderService(ApplicationDbContext context, ILogger<OrderService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<OrderViewModel>> GetMyOrdersAsync(string userId)
        {
            return await _context.Orders
                .AsNoTracking()
                .Where(order => order.ApplicationUserId == userId)
                .OrderByDescending(order => order.OrderDate)
                .Select(order => new OrderViewModel
                {
                    Id = order.Id,
                    OrderDate = order.OrderDate,
                    Status = order.Status,
                    TotalPrice = order.TotalPrice,
                    DeliveryAddress = order.DeliveryAddress,
                    PhoneNumber = order.PhoneNumber,
                    Notes = order.Notes,
                    Items = order.OrderItems.Select(item => new OrderItemViewModel
                    {
                        ProductName = item.Product!.Name,
                        ImageUrl = item.Product.ImageUrl,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    }).ToList()
                })
                .ToListAsync();
        }

        public async Task<List<AdminOrderSummaryResponse>> GetAllOrdersAsync()
        {
            return await _context.Orders
                .AsNoTracking()
                .OrderByDescending(order => order.OrderDate)
                .Select(order => new AdminOrderSummaryResponse(
                    order.Id,
                    order.ApplicationUser!.FullName,
                    order.Status.ToString(),
                    order.OrderDate,
                    order.TotalPrice))
                .ToListAsync();
        }

        public async Task<AdminOrderDetailsResponse?> GetOrderDetailsAsync(int orderId)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Where(order => order.Id == orderId)
                .Select(order => new AdminOrderDetailsResponse
                {
                    Id = order.Id,
                    OrderDate = order.OrderDate,
                    Status = order.Status,
                    TotalPrice = order.TotalPrice,
                    DeliveryAddress = order.DeliveryAddress,
                    PhoneNumber = order.PhoneNumber,
                    Notes = order.Notes,
                    CustomerName = order.ApplicationUser!.FullName,
                    CustomerEmail = order.ApplicationUser.Email,
                    Items = order.OrderItems.Select(item => new AdminOrderItemResponse
                    {
                        ProductId = item.ProductId,
                        ProductName = item.Product!.Name,
                        ImageUrl = item.Product.ImageUrl,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (order is not null)
            {
                order.AllowedNextStatuses = OrderStatusRules.GetAllowedNext(order.Status)
                    .Select(status => status.ToString())
                    .ToArray();
            }

            return order;
        }

        public async Task<UpdateOrderStatusResult> UpdateStatusAsync(int orderId, OrderStatus newStatus)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = await _context.Orders
                    .AsNoTracking()
                    .Where(order => order.Id == orderId)
                    .Select(order => new { order.Id, order.Status })
                    .FirstOrDefaultAsync();

                if (order is null)
                {
                    await transaction.RollbackAsync();
                    return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.NotFound);
                }

                if (!OrderStatusRules.CanTransition(order.Status, newStatus))
                {
                    await transaction.RollbackAsync();
                    _logger.LogWarning("Invalid status transition for OrderId {OrderId}", orderId);
                    return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.InvalidTransition);
                }

                var updated = await _context.Orders
                    .Where(current => current.Id == orderId && current.Status == order.Status)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(current => current.Status, newStatus));

                if (updated == 0)
                {
                    await transaction.RollbackAsync();
                    _logger.LogWarning("Order status update conflicted for OrderId {OrderId}", orderId);
                    return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.Conflict);
                }

                if (newStatus == OrderStatus.Cancelled)
                {
                    var items = await _context.OrderItems
                        .Where(item => item.OrderId == orderId)
                        .GroupBy(item => item.ProductId)
                        .Select(group => new { ProductId = group.Key, Quantity = group.Sum(item => item.Quantity) })
                        .ToListAsync();

                    foreach (var item in items)
                    {
                        await _context.Products
                            .Where(product => product.Id == item.ProductId)
                            .ExecuteUpdateAsync(update => update
                                .SetProperty(product => product.StockQuantity, product => product.StockQuantity + item.Quantity)
                                .SetProperty(product => product.IsAvailable, true));
                    }
                }

                await transaction.CommitAsync();
                _logger.LogInformation(
                    "Order {OrderId} status {From} -> {To}",
                    order.Id,
                    order.Status,
                    newStatus);
                if (newStatus == OrderStatus.Cancelled)
                {
                    _logger.LogInformation("Stock returned on cancellation for OrderId {OrderId}", order.Id);
                }

                return new UpdateOrderStatusResult(UpdateOrderStatusOutcome.Updated, newStatus.ToString());
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
