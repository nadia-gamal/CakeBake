using CakeBake.Common;
using CakeBake.Models;
using CakeBake.ViewModels.Products;

namespace CakeBake.Interfaces
{
    public interface IProductService
    {
        Task<List<Product>> GetAllAsync(int? categoryId = null, bool? isAvailable = null);

        Task<Product?> GetByIdAsync(int id);

        Task<Result> CreateAsync(CreateProductViewModel model);

        Task<Result> UpdateAsync(EditProductViewModel model);

        Task<Result> DeleteAsync(int id);

        Task<(List<Product> Products, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search = null,
        int? categoryId = null);

        Task<List<Product>> GetRelatedProductsAsync(int productId, int categoryId);
    }
}