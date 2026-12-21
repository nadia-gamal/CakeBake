using CakeBake.Enums;

namespace CakeBake.ViewModels.Orders
{
    public class AdminOrderDetailsResponse
    {
        public int Id { get; set; }

        public DateTime OrderDate { get; set; }

        public OrderStatus Status { get; set; }

        public decimal TotalPrice { get; set; }

        public string DeliveryAddress { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public string? Notes { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string? CustomerEmail { get; set; }

        public string[] AllowedNextStatuses { get; set; } = Array.Empty<string>();

        public List<AdminOrderItemResponse> Items { get; set; } = new();
    }

    public class AdminOrderItemResponse
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
    }
}
