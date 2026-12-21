using CakeBake.Common;
using CakeBake.Data;
using CakeBake.Interfaces;
using CakeBake.Models;
using CakeBake.ViewModels.Categories;
using Microsoft.EntityFrameworkCore;

namespace CakeBake.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;

        public CategoryService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Category>> GetAllAsync()
        {
            return await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        public async Task<Category?> GetByIdAsync(int id)
        {
            return await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Result> CreateAsync(CreateCategoryViewModel model)
        {
            bool exists = await _context.Categories.AnyAsync(c =>
                c.Name.ToLower() == model.Name.Trim().ToLower());

            if (exists)
            {
                return Result.Failure(new Error(
                    "CategoryAlreadyExists",
                    "Category already exists.",
                    ErrorType.Conflict));
            }

            var category = new Category
            {
                Name = model.Name.Trim()
            };

            _context.Categories.Add(category);

            await _context.SaveChangesAsync();

            return Result.Success();
        }

        public async Task<Result> UpdateAsync(EditCategoryViewModel model)
        {
            var category = await _context.Categories.FindAsync(model.Id);

            if (category == null)
            {
                return CategoryConflict();
            }

            bool exists = await _context.Categories.AnyAsync(c =>
                c.Id != model.Id &&
                c.Name.ToLower() == model.Name.Trim().ToLower());

            if (exists)
            {
                return CategoryConflict();
            }

            category.Name = model.Name.Trim();

            await _context.SaveChangesAsync();

            return Result.Success();
        }

        public async Task<Result> DeleteAsync(int id)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null || await _context.Products.AnyAsync(product => product.CategoryId == id))
            {
                return Result.Failure(new Error(
                    "CategoryContainsProducts",
                    "Cannot delete a category that contains products.",
                    ErrorType.Conflict));
            }

            _context.Categories.Remove(category);

            await _context.SaveChangesAsync();

            return Result.Success();
        }

        private static Result CategoryConflict() => Result.Failure(new Error(
            "CategoryAlreadyExists",
            "Category already exists.",
            ErrorType.Conflict));
    }
}