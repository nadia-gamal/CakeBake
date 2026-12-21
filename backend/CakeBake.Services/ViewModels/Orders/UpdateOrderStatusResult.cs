namespace CakeBake.ViewModels.Orders;

public enum UpdateOrderStatusOutcome
{
    Updated,
    NotFound,
    InvalidTransition,
    Conflict
}

public sealed record UpdateOrderStatusResult(UpdateOrderStatusOutcome Outcome, string? Status = null);
