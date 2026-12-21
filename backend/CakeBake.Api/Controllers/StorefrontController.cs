using CakeBake.Extensions;
using CakeBake.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController, Route("api/store")]
public sealed class StorefrontController(IStorefrontService storefront) : ControllerBase
{
    [HttpGet("home")]
    public async Task<IActionResult> Home()
    {
        var userId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;
        return Ok(await storefront.GetHomeAsync(userId));
    }

    [HttpGet("shop")]
    public async Task<IActionResult> Shop(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] int page = 1)
    {
        var userId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;
        return Ok(await storefront.GetShopAsync(userId, search, categoryId, page));
    }

    [HttpGet("about")]
    public IActionResult About() => Ok(new
    {
        brand = "CakeBake",
        title = "A little sweetness in every moment",
        description = "Freshly baked treats made with care.",
        image = "/assets/img/AboutBanner.jpg"
    });
}

