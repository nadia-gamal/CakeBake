using CakeBake.Configurations;
using CakeBake.Extensions;
using CakeBake.Interfaces;
using CakeBake.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CakeBake.Controllers;

[ApiController, Route("api/contact")]
public sealed class ContactController(IContactService contact) : ControllerBase
{
    [HttpPost, EnableRateLimiting(RateLimitPolicyNames.Contact)]
    public async Task<IActionResult> Send(ContactViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var result = await contact.SendMessageAsync(model);
        return result.IsSuccess
            ? Ok(new { message = "Your message has been sent successfully." })
            : this.ToErrorResult(result.Error!);
    }
}
