using CakeBake.Models;

namespace CakeBake.ViewModels.Shop;

public sealed record StorefrontHomeResponse(
    IReadOnlyList<ShopProductViewModel> FeaturedProducts,
    object[] BestSellers,
    IReadOnlyList<Product> NewArrivals,
    IReadOnlyList<Category> Categories);

public sealed record StorefrontShopResponse(
    IReadOnlyList<Category> Categories,
    IReadOnlyList<ShopProductViewModel> Products,
    int CurrentPage,
    int TotalPages,
    int TotalCount,
    string? Search,
    int? CategoryId);
