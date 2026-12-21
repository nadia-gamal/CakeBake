using CakeBake.ViewModels.Orders;

namespace CakeBake.Interfaces
{
    public interface IOrderService
    {
        Task<List<OrderViewModel>> GetMyOrdersAsync(string userId);

        Task<List<AdminOrderSummaryResponse>> GetAllOrdersAsync();

        Task<AdminOrderDetailsResponse?> GetOrderDetailsAsync(int orderId);

        Task<UpdateOrderStatusResult> UpdateStatusAsync(int orderId, CakeBake.Enums.OrderStatus newStatus);
    }
}
