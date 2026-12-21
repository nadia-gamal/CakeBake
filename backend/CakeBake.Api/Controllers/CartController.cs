using CakeBake.Contracts;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.ViewModels.Cart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController, Authorize, Route("api/cart")]
public sealed class CartController(ICartService cart) : ControllerBase
{
    private const int MaxQuantityPerRequest = 1000;

    private string UserId => User.GetUserId();

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        return Ok(await cart.GetCartAsync(UserId));
    }

    [HttpGet("count")]
    public async Task<IActionResult> Count()
    {
        return Ok(new { count = await cart.GetCartCountAsync(UserId) });
    }

    [HttpPost("items")]
    public async Task<IActionResult> Add(CartMutationRequest request)
    {
        if (request.Quantity < 1 || request.Quantity > MaxQuantityPerRequest)
            return BadRequest(new { message = "Invalid quantity." });

        var result = await cart.AddToCartAsync(UserId, request.ProductId, request.Quantity);

        if (result.Outcome == AddToCartOutcome.ProductUnavailable)
            return NotFound(new { message = "This product is not available." });

        if (result.Outcome == AddToCartOutcome.OutOfStock)
            return Conflict(new { message = "This product is out of stock." });

        if (result.Outcome is not (AddToCartOutcome.Added or AddToCartOutcome.AdjustedToStock))
            throw new InvalidOperationException($"Unsupported add-to-cart outcome: {result.Outcome}.");

        var cartView = await cart.GetCartAsync(UserId);
        var message = result.Outcome == AddToCartOutcome.Added
            ? "Product added to cart."
            : $"Only {result.AvailableStock} available. Quantity adjusted.";

        return Ok(new
        {
            message,
            cart = cartView,
            count = cartView.TotalItems
        });
    }

    [HttpPut("items")]
    public async Task<IActionResult> Update(CartUpdateRequest request)
    {
        if (request.Quantity < 0 || request.Quantity > MaxQuantityPerRequest)
            return BadRequest(new { message = "Invalid quantity." });

        var result = await cart.UpdateQuantityAsync(UserId, request.ProductId, request.Quantity);

        if (result.Outcome == UpdateCartOutcome.ItemNotFound)
            return NotFound(new { message = "Item not found in cart." });

        return result.Outcome switch
        {
            UpdateCartOutcome.Updated or UpdateCartOutcome.AdjustedToStock or UpdateCartOutcome.Removed =>
                Ok(await cart.GetCartAsync(UserId)),
            _ => throw new InvalidOperationException($"Unsupported update-cart outcome: {result.Outcome}.")
        };
    }

    [HttpPatch("items/quantity")]
    public async Task<IActionResult> Change(CartChangeRequest request)
    {
        if (request.Change == 0 || Math.Abs((long)request.Change) > MaxQuantityPerRequest)
            return BadRequest(new { message = "Invalid quantity." });

        var quantity = await cart.ChangeQuantityAsync(UserId, request.ProductId, request.Change);
        var cartView = await cart.GetCartAsync(UserId);

        return Ok(new
        {
            quantity,
            count = cartView.TotalItems,
            cart = cartView
        });
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        await cart.RemoveItemAsync(UserId, productId);
        return Ok(await cart.GetCartAsync(UserId));
    }
}
