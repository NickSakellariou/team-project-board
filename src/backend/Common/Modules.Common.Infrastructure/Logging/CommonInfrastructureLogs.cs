using Microsoft.Extensions.Logging;

namespace Modules.Common.Infrastructure.Logging;

/// <summary>
/// Every log event emitted by the shared infrastructure layer.
/// </summary>
/// <remarks>Ids: <c>docs/log-event-ids.md</c>.</remarks>
public static partial class CommonInfrastructureLogs
{
    /// <summary>The first event id reserved for this catalogue.</summary>
    public const int EventIdRangeStart = 3_000;

    /// <summary>The last event id reserved for this catalogue.</summary>
    public const int EventIdRangeEnd = 3_999;

    /// <summary>A module's authorization policies were registered.</summary>
    /// <remarks>Startup only; its absence explains an unexpected 403.</remarks>
    [LoggerMessage(
        EventId = 3_000,
        Level = LogLevel.Information,
        Message = "Registered {PolicyCount} authorization policies for module {ModuleName}")]
    public static partial void AuthorizationPoliciesRegistered(
        this ILogger logger,
        int policyCount,
        string moduleName);
}
