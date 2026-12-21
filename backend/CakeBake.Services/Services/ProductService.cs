using CakeBake.Common;
using CakeBake.Data;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.ViewModels.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CakeBake.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly ILogger<ProductService> _logger;

        public ProductService(
            ApplicationDbContext context,
            ICloudinaryService cloudinaryService,
            ILogger<ProductService> logger)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
            _logger = logger;
        }

        public async Task<List<Product>> GetAllAsync(int? categoryId = null, bool? isAvailable = null)
        {
            IQueryable<Product> query = _context.Products
                .AsNoTrackingWithIdentityResolution()
                .Include(p => p.Category);

            if (categoryId.HasValue)
            {
                query = query.Where(product => product.CategoryId == categoryId.Value);
            }

            if (isAvailable.HasValue)
            {
                query = query.Where(product => product.IsAvailable == isAvailable.Value);
            }

            return await query
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<(List<Product> Products, int TotalCount)> GetPagedAsync(
          int page,
          int pageSize,
          string? search = null,
          int? categoryId = null)
        {
            IQueryable<Product> query = _context.Products
                .AsNoTrackingWithIdentityResolution()
                .Include(p => p.Category);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var words = search
                    .Trim()
                    .ToLower()
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries);

                foreach (var word in words)
                {
                    query = query.Where(p =>
                        p.Name.ToLower().Contains(word));
                }
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            query = query.OrderBy(p => p.Name);

            var totalCount = await query.CountAsync();

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (products, totalCount);
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            return await _context.Products
                .AsNoTrackingWithIdentityResolution()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Result> CreateAsync(CreateProductViewModel model)
        {
            bool exists = await _context.Products.AnyAsync(p =>
                p.Name.ToLower() == model.Name.Trim().ToLower());

            if (exists)
            {
                return ProductNameConflict("A product with this name already exists.");
            }

            string? imageUrl = null;

            if (model.Image != null)
            {
                imageUrl = await _cloudinaryService
                    .UploadImageAsync(model.Image);
            }

            var product = new Product
            {
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                StockQuantity = model.StockQuantity,
                CategoryId = model.CategoryId,
                IsAvailable = model.StockQuantity > 0,
                ImageUrl = imageUrl
            };

            _context.Products.Add(product);

            await _context.SaveChangesAsync();
            _logger.LogInformation("Product created, ProductId {ProductId}", product.Id);

            return Result.Success();
        }

        public async Task<Result> UpdateAsync(EditProductViewModel model)
        {
            var product = await _context.Products.FindAsync(model.Id);

            if (product == null)
            {
                return ProductNameConflict("Product could not be updated. Check whether its name is already used.");
            }

            bool exists = await _context.Products.AnyAsync(p =>
                p.Id != model.Id &&
                p.Name.ToLower() == model.Name.Trim().ToLower());

            if (exists)
            {
                return ProductNameConflict("Product could not be updated. Check whether its name is already used.");
            }

            string? imageUrl = null;

            if (model.Image != null)
            {
                imageUrl = await _cloudinaryService.UploadImageAsync(model.Image);
            }

            if (imageUrl != null)
                product.ImageUrl = imageUrl;

            product.Name = model.Name.Trim();
            product.Description = model.Description.Trim();
            product.Price = model.Price;
            product.StockQuantity = model.StockQuantity;
            product.CategoryId = model.CategoryId;
            product.IsAvailable = model.StockQuantity > 0;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Product updated, ProductId {ProductId}", product.Id);

            return Result.Success();
        }

        public async Task<Result> DeleteAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
            {
                return Result.Success();
            }

            _context.Products.Remove(product);

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Product deleted, ProductId {ProductId}", product.Id);
                return Result.Success();
            }
            catch (DbUpdateException)
            {
                return Result.Failure(new Error(
                    "ProductLinkedToOrderHistory",
                    "This product is linked to existing order history and cannot be deleted.",
                    ErrorType.Conflict));
            }
        }

        public async Task<List<Product>> GetRelatedProductsAsync(int productId, int categoryId)
        {
            return await _context.Products
                .AsNoTrackingWithIdentityResolution()
                .Include(p => p.Category)
                .Where(p =>
                    p.CategoryId == categoryId &&
                    p.Id != productId)
                .OrderBy(x => Guid.NewGuid())
                .Take(3)
                .ToListAsync();
        }

        private static Result ProductNameConflict(string message) => Result.Failure(new Error(
            "ProductNameConflict",
            message,
            ErrorType.Conflict));
    }
}