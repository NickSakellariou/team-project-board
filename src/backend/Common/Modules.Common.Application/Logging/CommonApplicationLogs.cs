using Microsoft.Extensions.Logging;

namespace Modules.Common.Application.Logging;

/// <summary>
/// Every log event emitted by the shared application layer.
/// </summary>
/// <remarks>Ids: <c>docs/log-event-ids.md</c>.</remarks>
public static partial class CommonApplicationLogs
{
    /// <summary>The first event id reserved for this catalogue.</summary>
    public const int EventIdRangeStart = 2_000;

    /// <summary>The last event id reserved for this catalogue.</summary>
    public const int EventIdRangeEnd = 2_999;

    /// <summary>A request failed validation before reaching its handler.</summary>
    /// <remarks>One event for every use case; <c>ContextMessage</c> (e.g. "Register user") says which.</remarks>
    [LoggerMessage(
        EventId = 2_000,
        Level = LogLevel.Warning,
        Message = "{ContextMessage}: {ValidationErrors}")]
    public static partial void ValidationFailed(
        this ILogger logger,
        string contextMessage,
        string validationErrors);
}
