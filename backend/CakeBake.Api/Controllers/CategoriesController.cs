using CakeBake.Constants;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.ViewModels.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController, Route("api/categories")]
public sealed class CategoriesController(ICategoryService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await service.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var category = await service.GetByIdAsync(id);
        return category is null ? NotFound() : Ok(category);
    }

    [Authorize(Roles = Roles.Admin), HttpPost]
    public async Task<IActionResult> Create(CreateCategoryViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await service.CreateAsync(model);
        return result.IsSuccess
            ? Ok(new { message = "Category created successfully." })
            : this.ToErrorResult(result.Error!);
    }

    [Authorize(Roles = Roles.Admin), HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EditCategoryViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await service.UpdateAsync(model);
        return result.IsSuccess
            ? Ok(new { message = "Category updated successfully." })
            : this.ToErrorResult(result.Error!);
    }

    [Authorize(Roles = Roles.Admin), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await service.DeleteAsync(id);
        return result.IsSuccess ? NoContent() : this.ToErrorResult(result.Error!);
    }
}

