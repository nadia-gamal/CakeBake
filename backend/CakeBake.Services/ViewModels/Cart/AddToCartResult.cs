namespace CakeBake.ViewModels.Cart
{
    public enum AddToCartOutcome
    {
        Added,
        AdjustedToStock,
        ProductUnavailable,
        OutOfStock
    }

    public record AddToCartResult(AddToCartOutcome Outcome, int Quantity, int AvailableStock);
}
