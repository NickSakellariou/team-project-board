using Microsoft.Extensions.Logging;

namespace Modules.Common.API.Logging;

/// <summary>
/// Every log event emitted by the shared API layer.
/// </summary>
/// <remarks>
/// Request-pipeline events only; module concepts go in the module's catalogue. Ids:
/// <c>docs/log-event-ids.md</c>.
/// </remarks>
public static partial class CommonApiLogs
{
    /// <summary>The first event id reserved for this catalogue.</summary>
    public const int EventIdRangeStart = 1_000;

    /// <summary>The last event id reserved for this catalogue.</summary>
    public const int EventIdRangeEnd = 1_999;

    /// <summary>An exception escaped a request and was turned into a 500.</summary>
    /// <remarks>Always a bug or an outage (expected failures are 4xx results), so alert on it.</remarks>
    [LoggerMessage(
        EventId = 1_000,
        Level = LogLevel.Error,
        Message = "Unhandled exception while processing {Method} {Path}")]
    public static partial void UnhandledException(
        this ILogger logger,
        Exception exception,
        string method,
        string path);
}
