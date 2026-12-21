using CakeBake.Api.Middleware;
using CakeBake.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace CakeBake.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        this.logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdItemKey]?.ToString()
            ?? context.TraceIdentifier;
        context.Response.Headers[CorrelationIdMiddleware.CorrelationIdHeader] = correlationId;

        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation(exception, "Request cancelled with CorrelationId {CorrelationId}", correlationId);
            return true;
        }

        var (statusCode, message) = exception switch
        {
            ImageUploadFailedException => (StatusCodes.Status502BadGateway, "Image upload failed. Please try again."),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "The record was modified by someone else. Please reload and try again."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred. Please try again later.")
        };

        logger.LogError(exception, "Unhandled exception with CorrelationId {CorrelationId}", correlationId);
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { message, correlationId }, cancellationToken);
        return true;
    }
}
