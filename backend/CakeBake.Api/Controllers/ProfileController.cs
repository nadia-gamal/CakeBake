using CakeBake.Constants;
using CakeBake.Exceptions;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Controllers;

[ApiController, Authorize(Roles = Roles.Customer), Route("api/profile")]
public sealed class ProfileController(ICustomerService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var profile = await service.GetProfileAsync(User.GetUserId());
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut, Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> Update([FromForm] EditProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var result = await service.UpdateProfileAsync(User.GetUserId(), model);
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

