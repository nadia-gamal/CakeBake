namespace CakeBake.ViewModels.Orders;

public sealed record AdminOrderSummaryResponse(
    int OrderId,
    string CustomerName,
    string Status,
    DateTime OrderDate,
    decimal TotalPrice);
