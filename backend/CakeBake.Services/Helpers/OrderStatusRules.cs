using CakeBake.Enums;

namespace CakeBake.Services.Helpers;

public static class OrderStatusRules
{
    private static readonly IReadOnlyDictionary<OrderStatus, IReadOnlyList<OrderStatus>> AllowedTransitions =
        new Dictionary<OrderStatus, IReadOnlyList<OrderStatus>>
        {
            [OrderStatus.Pending] = Array.AsReadOnly(new[] { OrderStatus.Preparing, OrderStatus.Cancelled }),
            [OrderStatus.Preparing] = Array.AsReadOnly(new[] { OrderStatus.OutForDelivery, OrderStatus.Cancelled }),
            [OrderStatus.OutForDelivery] = Array.AsReadOnly(new[] { OrderStatus.Delivered, OrderStatus.Cancelled }),
            [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
            [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
        };

    public static IReadOnlyList<OrderStatus> GetAllowedNext(OrderStatus current)
    {
        return AllowedTransitions.TryGetValue(current, out var allowedNext)
            ? allowedNext
            : Array.Empty<OrderStatus>();
    }

    public static bool CanTransition(OrderStatus from, OrderStatus to)
    {
        return GetAllowedNext(from).Contains(to);
    }
}
