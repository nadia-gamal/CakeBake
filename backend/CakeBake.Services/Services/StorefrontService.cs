using CakeBake.Data;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.ViewModels.Shop;
using Microsoft.EntityFrameworkCore;

namespace CakeBake.Services;

public sealed class StorefrontService : IStorefrontService
{
    private const int ShopPageSize = 6;

    private readonly ApplicationDbContext context;
    private readonly ICartService cart;

    public StorefrontService(ApplicationDbContext context, ICartService cart)
    {
        this.context = context;
        this.cart = cart;
    }

    public async Task<StorefrontHomeResponse> GetHomeAsync(string? userId)
    {
        var latestProducts = await context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .OrderByDescending(product => product.Id)
            .Take(12)
            .ToListAsync();
        var cartQuantities = userId is null
            ? new Dictionary<int, int>()
            : await cart.GetCartQuantitiesAsync(userId);
        var categories = await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync();

        var featuredProducts = latestProducts
            .OrderBy(_ => Guid.NewGuid())
            .Take(3)
            .Select(product => MapShopProduct(product, cartQuantities))
            .ToArray();

        return new StorefrontHomeResponse(
            featuredProducts,
            Array.Empty<object>(),
            latestProducts.Take(6).ToArray(),
            categories);
    }

    public async Task<StorefrontShopResponse> GetShopAsync(
        string? userId,
        string? search,
        int? categoryId,
        int page)
    {
        page = Math.Max(1, page);

        IQueryable<Product> query = context.Products
            .AsNoTracking()
            .Include(product => product.Category);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var words = search
                .Trim()
                .ToLower()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            foreach (var word in words)
            {
                query = query.Where(product => product.Name.ToLower().Contains(word));
            }
        }

        if (categoryId.HasValue)
        {
            query = query.Where(product => product.CategoryId == categoryId.Value);
        }

        query = query.OrderBy(product => product.Name);
        var totalCount = await query.CountAsync();
        var products = await query
            .Skip((page - 1) * ShopPageSize)
            .Take(ShopPageSize)
            .ToListAsync();
        var cartQuantities = userId is null
            ? new Dictionary<int, int>()
            : await cart.GetCartQuantitiesAsync(userId);
        var categories = await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync();

        var shopProducts = products
            .Select(product => MapShopProduct(product, cartQuantities))
            .ToArray();

        return new StorefrontShopResponse(
            categories,
            shopProducts,
            page,
            (int)Math.Ceiling(totalCount / (double)ShopPageSize),
            totalCount,
            search,
            categoryId);
    }

    private static ShopProductViewModel MapShopProduct(
        Product product,
        IReadOnlyDictionary<int, int> cartQuantities)
    {
        return new ShopProductViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            CategoryName = product.Category?.Name,
            CartQuantity = cartQuantities.GetValueOrDefault(product.Id),
            IsAvailable = product.IsAvailable,
            StockQuantity = product.StockQuantity
        };
    }
}
