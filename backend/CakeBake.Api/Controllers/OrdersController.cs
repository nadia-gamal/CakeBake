using CakeBake.Constants;
using CakeBake.Contracts;
using CakeBake.Enums;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.Services.Helpers;
using CakeBake.ViewModels.Checkout;
using CakeBake.ViewModels.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(ICartService cart, IOrderService orders) : ControllerBase
{
    private string UserId => User.GetUserId();

    [HttpGet("checkout")]
    public async Task<IActionResult> Checkout()
    {
        return Ok(await cart.GetCheckoutAsync(UserId));
    }

    [HttpPost]
    public async Task<IActionResult> PlaceOrder(CheckoutRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.DeliveryAddress))
        {
            return BadRequest(new { message = "Delivery address and a valid phone number are required." });
        }

        var phoneNumber = PhoneNumberNormalizer.Normalize(request.PhoneNumber);
        if (string.IsNullOrEmpty(phoneNumber) || !PhoneNumberNormalizer.IsValid(phoneNumber))
        {
            return BadRequest(new { message = "Please enter a valid phone number." });
        }

        var checkoutViewModel = new CheckoutViewModel
        {
            DeliveryAddress = request.DeliveryAddress,
            PhoneNumber = phoneNumber,
            Notes = request.Notes
        };
        var placed = await cart.PlaceOrderAsync(UserId, checkoutViewModel);

        return placed
            ? Ok(new { message = "Your order has been placed successfully." })
            : Conflict(new { message = "We couldn't place your order. Your cart may be empty, or some items are out of stock." });
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        return Ok(await orders.GetMyOrdersAsync(UserId));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public async Task<IActionResult> All()
    {
        return Ok(await orders.GetAllOrdersAsync());
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var order = await orders.GetOrderDetailsAsync(id);
        if (order is null)
        {
            return NotFound();
        }

        return Ok(order);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        if (!Enum.IsDefined(request.Status))
        {
            return BadRequest(new { message = "Invalid order status." });
        }

        var result = await orders.UpdateStatusAsync(id, request.Status);
        return result.Outcome switch
        {
            UpdateOrderStatusOutcome.Updated => Ok(new
            {
                message = "Order status updated successfully.",
                status = result.Status
            }),
            UpdateOrderStatusOutcome.NotFound => NotFound(new { message = "Order not found." }),
            UpdateOrderStatusOutcome.InvalidTransition => Conflict(new { message = "This status change is not allowed." }),
            UpdateOrderStatusOutcome.Conflict => Conflict(new { message = "The order was modified by someone else. Please reload and try again." }),
            _ => throw new InvalidOperationException("Unknown order status update outcome.")
        };
    }
}
