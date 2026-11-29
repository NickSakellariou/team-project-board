namespace TeamProjectBoard.Host.Logging;

/// <summary>
/// Every log event emitted by the composition root.
/// </summary>
/// <remarks>
/// Startup and seeding: what the app did while wiring itself up. Ids: <c>docs/log-event-ids.md</c>.
/// </remarks>
public static partial class HostLogs
{
    /// <summary>The first event id reserved for this catalogue.</summary>
    public const int EventIdRangeStart = 4_000;

    /// <summary>The last event id reserved for this catalogue.</summary>
    public const int EventIdRangeEnd = 4_999;

    /// <summary>A system role did not exist and was created.</summary>
    [LoggerMessage(
        EventId = 4_000,
        Level = LogLevel.Information,
        Message = "Created role {RoleName}")]
    public static partial void RoleCreated(this ILogger logger, string roleName);

    /// <summary>A permission claim (e.g. <c>users:delete</c>) was attached to a role.</summary>
    [LoggerMessage(
        EventId = 4_001,
        Level = LogLevel.Information,
        Message = "Granted {Permission} to the {RoleName} role")]
    public static partial void PermissionGranted(this ILogger logger, string permission, string roleName);

    /// <summary>No seed admin credentials were configured, so none was created.</summary>
    [LoggerMessage(
        EventId = 4_002,
        Level = LogLevel.Information,
        Message = "No seed admin configured; skipping.")]
    public static partial void SeedAdminNotConfigured(this ILogger logger);

    /// <summary>Identity refused to create the seed admin account.</summary>
    [LoggerMessage(
        EventId = 4_003,
        Level = LogLevel.Error,
        Message = "Could not seed the admin account: {IdentityErrors}")]
    public static partial void SeedAdminCreationFailed(this ILogger logger, string identityErrors);

    /// <summary>A development admin account was created.</summary>
    /// <remarks>Warning: an account with a known password now exists; outside Development that's an incident.</remarks>
    [LoggerMessage(
        EventId = 4_004,
        Level = LogLevel.Warning,
        Message = "Seeded development admin {Email}. This account exists only in Development.")]
    public static partial void SeededDevelopmentAdmin(this ILogger logger, string email);
}
