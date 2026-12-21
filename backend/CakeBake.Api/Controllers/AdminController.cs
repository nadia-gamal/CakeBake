using CakeBake.Constants;
using CakeBake.Exceptions;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.ViewModels.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController, Authorize(Roles = Roles.Admin), Route("api/admin")]
public sealed class AdminController(IAdminService admin, ISettingsService settings) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        return Ok(await admin.GetDashboardAsync());
    }

    [HttpGet("customers")]
    public async Task<IActionResult> Customers()
    {
        return Ok(await admin.GetCustomersAsync());
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications()
    {
        return Ok(await admin.GetNotificationsAsync());
    }

    [HttpGet("contact-messages")]
    public async Task<IActionResult> ContactMessages([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        return Ok(await admin.GetContactMessagesAsync(page, pageSize));
    }

    [HttpDelete("contact-messages/{id:int}")]
    public async Task<IActionResult> DeleteContactMessage(int id)
    {
        var result = await admin.DeleteContactMessageAsync(id);
        return result.IsSuccess ? NoContent() : this.ToErrorResult(result.Error!);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> Settings()
    {
        var profile = await settings.GetProfileAsync(User.GetUserId());
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut("settings"), Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> UpdateSettings([FromForm] ProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await settings.UpdateProfileAsync(User.GetUserId(), model);
            return result.IsSuccess
                ? Ok(new { message = "Profile updated successfully." })
                : this.ToErrorResult(result.Error!);
        }
        catch (ImageUploadFailedException)
        {
            return StatusCode(502, new { message = "Image upload failed. Please try again." });
        }
    }
}

