namespace CakeBake.ViewModels.Cart
{
    public enum UpdateCartOutcome
    {
        Updated,
        AdjustedToStock,
        Removed,
        ItemNotFound
    }

    public record UpdateCartResult(UpdateCartOutcome Outcome, int Quantity, int AvailableStock);
}
