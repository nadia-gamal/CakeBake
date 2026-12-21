using Serilog.Context;

namespace CakeBake.Api.Middleware;

public sealed class CorrelationIdMiddleware
{
    public const string CorrelationIdItemKey = "CorrelationId";
    public const string CorrelationIdHeader = "X-Correlation-Id";
    private readonly RequestDelegate next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        this.next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var suppliedCorrelationId = context.Request.Headers[CorrelationIdHeader].ToString();
        var correlationId = IsValidCorrelationId(suppliedCorrelationId)
            ? suppliedCorrelationId
            : Guid.NewGuid().ToString();

        context.Items[CorrelationIdItemKey] = correlationId;
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }

    private static bool IsValidCorrelationId(string correlationId) =>
        correlationId.Length is > 0 and <= 128
        && correlationId.All(character => character is >= ' ' and <= '~');
}
