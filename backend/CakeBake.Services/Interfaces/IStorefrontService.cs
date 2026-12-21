using CakeBake.ViewModels.Shop;

namespace CakeBake.Interfaces;

public interface IStorefrontService
{
    Task<StorefrontHomeResponse> GetHomeAsync(string? userId);

    Task<StorefrontShopResponse> GetShopAsync(string? userId, string? search, int? categoryId, int page);
}
