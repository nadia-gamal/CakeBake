using CakeBake.Data;
using CakeBake.Enums;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.Services.Helpers;
using CakeBake.ViewModels.Cart;
using CakeBake.ViewModels.Checkout;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CakeBake.Services
{
    public class CartService : ICartService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CartService> _logger;

        public CartService(ApplicationDbContext context, ILogger<CartService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<AddToCartResult> AddToCartAsync(string userId, int productId, int quantity)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null || !product.IsAvailable)
                return new AddToCartResult(AddToCartOutcome.ProductUnavailable, 0, product?.StockQuantity ?? 0);

            if (product.StockQuantity <= 0)
                return new AddToCartResult(AddToCartOutcome.OutOfStock, 0, product.StockQuantity);

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
            {
                cart = new Cart
                {
                    ApplicationUserId = userId
                };

                _context.Carts.Add(cart);
            }

            var cartItem = cart.CartItems
                .FirstOrDefault(ci => ci.ProductId == productId);
            var desiredQuantity = (long)(cartItem?.Quantity ?? 0) + quantity;
            var targetQuantity = (int)Math.Min(desiredQuantity, product.StockQuantity);

            if (cartItem == null)
            {
                cart.CartItems.Add(new CartItem
                {
                    ProductId = productId,
                    Quantity = targetQuantity,
                    UnitPrice = product.Price
                });
            }
            else
            {
                cartItem.Quantity = targetQuantity;
                cartItem.UnitPrice = product.Price;
            }

            await _context.SaveChangesAsync();

            var outcome = targetQuantity < desiredQuantity
                ? AddToCartOutcome.AdjustedToStock
                : AddToCartOutcome.Added;

            return new AddToCartResult(outcome, targetQuantity, product.StockQuantity);
        }

        public async Task<CartViewModel> GetCartAsync(string userId)
        {
            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
                return new CartViewModel();

            var model = new CartViewModel();

            model.Items = cart.CartItems
                .Select(ci => new CartItemViewModel
                {
                    ProductId = ci.ProductId,
                    ProductName = ci.Product!.Name,
                    ImageUrl = ci.Product.ImageUrl,
                    UnitPrice = ci.Product.Price,
                    Quantity = ci.Quantity,
                    StockQuantity = ci.Product.StockQuantity,
                    IsAvailable = ci.Product.IsAvailable
                })
                .ToList();

            return model;
        }

        public async Task<int> GetCartCountAsync(string userId)
        {
            return await _context.CartItems
                .AsNoTracking()
                .Where(ci => ci.Cart!.ApplicationUserId == userId)
                .SumAsync(ci => ci.Quantity);
        }

        public async Task RemoveItemAsync(string userId, int productId)
        {
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci =>
                    ci.ProductId == productId &&
                    ci.Cart!.ApplicationUserId == userId);

            if (cartItem == null)
                return;

            _context.CartItems.Remove(cartItem);

            await _context.SaveChangesAsync();
        }

        public async Task<UpdateCartResult> UpdateQuantityAsync(string userId, int productId, int quantity)
        {
            var cartItem = await _context.CartItems
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci =>
                    ci.ProductId == productId &&
                    ci.Cart!.ApplicationUserId == userId);

            if (cartItem == null)
                return new UpdateCartResult(UpdateCartOutcome.ItemNotFound, 0, 0);

            var product = cartItem.Product;
            var availableStock = product?.StockQuantity ?? 0;

            if (quantity <= 0 || product == null || !product.IsAvailable || product.StockQuantity <= 0)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
                return new UpdateCartResult(UpdateCartOutcome.Removed, 0, availableStock);
            }

            var targetQuantity = Math.Min(quantity, product.StockQuantity);
            cartItem.Quantity = targetQuantity;
            cartItem.UnitPrice = product.Price;
            await _context.SaveChangesAsync();

            var outcome = targetQuantity < quantity
                ? UpdateCartOutcome.AdjustedToStock
                : UpdateCartOutcome.Updated;

            return new UpdateCartResult(outcome, targetQuantity, product.StockQuantity);
        }

        public async Task<CheckoutViewModel> GetCheckoutAsync(string userId)
        {
            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.CartItems)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
                return new CheckoutViewModel();

            return new CheckoutViewModel
            {
                Items = cart.CartItems.Select(x => new CartItemViewModel
                {
                    ProductId = x.ProductId,
                    ProductName = x.Product!.Name,
                    ImageUrl = x.Product.ImageUrl,
                    Quantity = x.Quantity,
                    UnitPrice = x.Product.Price,
                    StockQuantity = x.Product.StockQuantity,
                    IsAvailable = x.Product.IsAvailable
                }).ToList(),

                GrandTotal = cart.CartItems.Sum(x => x.Product!.Price * x.Quantity)
            };
        }

        public async Task<bool> PlaceOrderAsync(string userId, CheckoutViewModel model)
        {
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null || !cart.CartItems.Any())
                return false;

            // Quick check: every product must still be available with enough stock
            var hasProblem = cart.CartItems
                .GroupBy(ci => ci.ProductId)
                .Any(g =>
                {
                    var product = g.First().Product;
                    return product == null
                        || !product.IsAvailable
                        || product.StockQuantity < g.Sum(x => x.Quantity);
                });

            if (hasProblem)
            {
                _logger.LogWarning("Insufficient stock at checkout for UserId {UserId}", userId);
                return false;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = new Order
                {
                    ApplicationUserId = userId,
                    DeliveryAddress = model.DeliveryAddress,
                    PhoneNumber = PhoneNumberNormalizer.Normalize(model.PhoneNumber),
                    Notes = model.Notes,
                    OrderDate = DateTime.Now,
                    Status = OrderStatus.Pending,
                    TotalPrice = cart.CartItems.Sum(x => x.Product!.Price * x.Quantity)
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // Decrease stock atomically in the database:
                // it only succeeds if enough stock is still there at this exact moment.
                foreach (var group in cart.CartItems.GroupBy(ci => ci.ProductId))
                {
                    var qty = group.Sum(x => x.Quantity);

                    var updated = await _context.Products
                        .Where(p => p.Id == group.Key && p.StockQuantity >= qty)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(p => p.StockQuantity, p => p.StockQuantity - qty)
                            .SetProperty(p => p.IsAvailable, p => p.StockQuantity - qty > 0));

                    if (updated == 0)
                    {
                        await transaction.RollbackAsync();
                        _logger.LogWarning("Insufficient stock at checkout for UserId {UserId}", userId);
                        return false;
                    }
                }

                foreach (var item in cart.CartItems)
                {
                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.Product!.Price
                    });
                }

                _context.CartItems.RemoveRange(cart.CartItems);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                _logger.LogInformation(
                    "Order {OrderId} placed by UserId {UserId}, total {Total}",
                    order.Id,
                    userId,
                    order.TotalPrice);
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<int>> GetProductIdsInCartAsync(string userId)
        {
            return await _context.CartItems
                .AsNoTracking()
                .Where(ci => ci.Cart!.ApplicationUserId == userId)
                .Select(ci => ci.ProductId)
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> GetCartQuantitiesAsync(string userId)
        {
            return await _context.CartItems
                .AsNoTracking()
                .Where(ci => ci.Cart!.ApplicationUserId == userId)
                .GroupBy(ci => ci.ProductId)
                .ToDictionaryAsync(
                    g => g.Key,
                    g => g.Sum(x => x.Quantity)
                );
        }

        public async Task<int> ChangeQuantityAsync(string userId, int productId, int change)
        {
            var cartItem = await _context.CartItems
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci =>
                    ci.ProductId == productId &&
                    ci.Cart!.ApplicationUserId == userId);

            if (cartItem == null)
                return 0;

            var availableStock = Math.Max(0, cartItem.Product!.StockQuantity);
            var desiredQuantity = (long)cartItem.Quantity + change;
            var targetQuantity = (int)Math.Clamp(desiredQuantity, 0L, (long)availableStock);

            if (targetQuantity == 0)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
                return 0;
            }

            cartItem.Quantity = targetQuantity;
            cartItem.UnitPrice = cartItem.Product.Price;
            await _context.SaveChangesAsync();

            return cartItem.Quantity;
        }

        public async Task<(decimal ItemTotal, decimal GrandTotal)> GetTotalsAsync(string userId, int productId)
        {
            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.CartItems)
                .ThenInclude(ci => ci.Product)
                .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

            if (cart == null)
                return (0, 0);

            var item = cart.CartItems.FirstOrDefault(x => x.ProductId == productId);

            decimal itemTotal = 0;

            if (item != null)
                itemTotal = item.Product!.Price * item.Quantity;

            decimal grandTotal = cart.CartItems.Sum(x => x.Product!.Price * x.Quantity);

            return (itemTotal, grandTotal);
        }
    }
}