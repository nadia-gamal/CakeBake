namespace CakeBake.Common;

public sealed record Error(
    string Code,
    string Message,
    ErrorType Type,
    IReadOnlyList<string>? Details = null,
    TimeSpan? RetryAfter = null);
