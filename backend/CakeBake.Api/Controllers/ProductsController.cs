using CakeBake.Constants;
using CakeBake.Exceptions;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.ViewModels.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController, Route("api/products")]
public sealed class ProductsController(IProductService products, ICartService cart) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? categoryId, [FromQuery] bool? isAvailable)
    {
        var list = await products.GetAllAsync(categoryId, isAvailable);
        return Ok(list);
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 6)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var result = await products.GetPagedAsync(page, pageSize, search, categoryId);
        return Ok(new
        {
            items = result.Products,
            totalCount = result.TotalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(result.TotalCount / (double)pageSize)
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var product = await products.GetByIdAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var related = await products.GetRelatedProductsAsync(product.Id, product.CategoryId);
        var quantities = User.Identity?.IsAuthenticated == true
            ? await cart.GetCartQuantitiesAsync(User.GetUserId())
            : new Dictionary<int, int>();
        return Ok(new
        {
            product,
            relatedProducts = related,
            cartQuantity = quantities.GetValueOrDefault(id)
        });
    }

    [Authorize(Roles = Roles.Admin), HttpPost, Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] CreateProductViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await products.CreateAsync(model);
            return result.IsSuccess
                ? Ok(new { message = "Product created successfully." })
                : this.ToErrorResult(result.Error!);
        }
        catch (ImageUploadFailedException)
        {
            return StatusCode(502, new { message = "Image upload failed. Please try again." });
        }
    }

    [Authorize(Roles = Roles.Admin), HttpPut("{id:int}"), Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> Update(int id, [FromForm] EditProductViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await products.UpdateAsync(model);
            return result.IsSuccess
                ? Ok(new { message = "Product updated successfully." })
                : this.ToErrorResult(result.Error!);
        }
        catch (ImageUploadFailedException)
        {
            return StatusCode(502, new { message = "Image upload failed. Please try again." });
        }
    }

    [Authorize(Roles = Roles.Admin), HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await products.DeleteAsync(id);
        return result.IsSuccess ? NoContent() : this.ToErrorResult(result.Error!);
    }
}

