using System.Globalization;
using CakeBake.Common;
using Microsoft.AspNetCore.Mvc;

namespace CakeBake.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToErrorResult(this ControllerBase controller, Error error)
    {
        ArgumentNullException.ThrowIfNull(controller);
        ArgumentNullException.ThrowIfNull(error);

        if (error.Type == ErrorType.TooManyRequests && error.RetryAfter.HasValue)
        {
            var retryAfterSeconds = Math.Max(0, (int)Math.Ceiling(error.RetryAfter.Value.TotalSeconds));
            controller.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        }

        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            ErrorType.Failure => StatusCodes.Status500InternalServerError,
            _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Unsupported error type.")
        };

        object body = error.Details is null
            ? new { message = error.Message }
            : new { message = error.Message, errors = error.Details };

        return controller.StatusCode(statusCode, body);
    }
}
