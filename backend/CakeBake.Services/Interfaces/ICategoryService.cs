using CakeBake.Common;
using CakeBake.Models;
using CakeBake.ViewModels.Categories;

namespace CakeBake.Interfaces
{
    public interface ICategoryService
    {
        Task<List<Category>> GetAllAsync();

        Task<Category?> GetByIdAsync(int id);

        Task<Result> CreateAsync(CreateCategoryViewModel model);

        Task<Result> UpdateAsync(EditCategoryViewModel model);

        Task<Result> DeleteAsync(int id);
    }
}