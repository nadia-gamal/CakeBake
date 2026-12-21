namespace CakeBake.ViewModels.Admin;

public sealed record DashboardResponse(
    int ProductsCount,
    int CategoriesCount,
    int OrdersCount,
    int UsersCount,
    int OutOfStockCount,
    int PendingOrders);

public sealed record CustomerResponse(
    string Id,
    string FullName,
    string? Email,
    string? ImageUrl,
    int OrdersCount);

public sealed record NotificationResponse(
    int OrderId,
    string CustomerName,
    string Status,
    DateTime OrderDate);

public sealed record ContactMessageResponse(
    int Id,
    string Name,
    string Email,
    string? Phone,
    string Subject,
    string Message,
    DateTime SentAt);

public sealed record PagedContactMessagesResponse(
    IReadOnlyList<ContactMessageResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
