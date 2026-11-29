using Microsoft.Extensions.Logging;

namespace Modules.Users.Domain.Logging;

/// <summary>
/// Every log event the Users module can emit.
/// </summary>
/// <remarks>
/// <para>
/// In Domain because both Features and Infrastructure log. Ids are permanent and never
/// reused; see <c>docs/log-event-ids.md</c> and the <c>adding-a-log</c> skill.
/// </para>
/// <para>
/// Never log passwords, tokens, hashes or security stamps. A failed login records the email,
/// a successful one only the id (see <c>docs/concepts/observability.md</c>).
/// </para>
/// </remarks>
public static partial class UserLogs
{
    /// <summary>The first event id reserved for this catalogue.</summary>
    public const int EventIdRangeStart = 10_000;

    /// <summary>The last event id reserved for this catalogue.</summary>
    public const int EventIdRangeEnd = 10_999;

    // Authentication: 10000-10099

    /// <summary>A sign-in was attempted with an email that has no account.</summary>
    [LoggerMessage(
        EventId = 10_000,
        Level = LogLevel.Information,
        Message = "Login attempted for unknown email {Email}")]
    public static partial void LoginAttemptedForUnknownEmail(this ILogger logger, string email);

    /// <summary>A sign-in was attempted against a locked-out account.</summary>
    [LoggerMessage(
        EventId = 10_001,
        Level = LogLevel.Warning,
        Message = "Login attempted for locked-out user {UserId}")]
    public static partial void LoginAttemptedForLockedOutUser(this ILogger logger, string userId);

    /// <summary>A sign-in failed because the password did not match.</summary>
    [LoggerMessage(
        EventId = 10_002,
        Level = LogLevel.Information,
        Message = "Failed login for user {UserId}")]
    public static partial void LoginFailed(this ILogger logger, string userId);

    /// <summary>A user signed in successfully.</summary>
    [LoggerMessage(
        EventId = 10_003,
        Level = LogLevel.Information,
        Message = "User {UserId} signed in")]
    public static partial void UserSignedIn(this ILogger logger, string userId);

    /// <summary>A refresh used a token that is not in the database; the user id comes from the expired access token.</summary>
    [LoggerMessage(
        EventId = 10_004,
        Level = LogLevel.Warning,
        Message = "Refresh attempted with an unknown token for user {UserId}")]
    public static partial void RefreshTokenNotFound(this ILogger logger, string userId);

    /// <summary>A spent refresh token was presented again, so all the user's tokens were invalidated.</summary>
    /// <remarks>The one event here worth alerting on: a buggy client or a stolen token.</remarks>
    [LoggerMessage(
        EventId = 10_005,
        Level = LogLevel.Warning,
        Message = "Refresh token replay detected for user {UserId}. Invalidating all of their tokens.")]
    public static partial void RefreshTokenReplayDetected(this ILogger logger, string userId);

    /// <summary>A refresh token was presented with an access token it was not issued with.</summary>
    [LoggerMessage(
        EventId = 10_006,
        Level = LogLevel.Warning,
        Message = "Refresh token does not match the supplied access token for user {UserId}")]
    public static partial void RefreshTokenAccessTokenMismatch(this ILogger logger, string userId);

    /// <summary>An access token presented for refresh failed validation.</summary>
    [LoggerMessage(
        EventId = 10_007,
        Level = LogLevel.Information,
        Message = "Rejected an access token during refresh")]
    public static partial void AccessTokenRejectedDuringRefresh(this ILogger logger, Exception exception);

    // Account lifecycle: 10100-10199

    /// <summary>Identity refused to create the account; <paramref name="identityErrors"/> is its error codes, comma separated.</summary>
    [LoggerMessage(
        EventId = 10_100,
        Level = LogLevel.Information,
        Message = "Registration rejected for {Email}: {IdentityErrors}")]
    public static partial void RegistrationRejected(this ILogger logger, string email, string identityErrors);

    /// <summary>An account was created but could not get the default role, so it was rolled back.</summary>
    /// <remarks>Error, not Warning: it means role seeding never ran, so no registration can succeed.</remarks>
    [LoggerMessage(
        EventId = 10_101,
        Level = LogLevel.Error,
        Message = "Created user {UserId} but could not assign the default role. The account was rolled back.")]
    public static partial void DefaultRoleAssignmentFailed(this ILogger logger, string userId);

    /// <summary>An account was created.</summary>
    [LoggerMessage(
        EventId = 10_102,
        Level = LogLevel.Information,
        Message = "Registered user {UserId}")]
    public static partial void UserRegistered(this ILogger logger, string userId);

    /// <summary>A user's profile was updated.</summary>
    [LoggerMessage(
        EventId = 10_103,
        Level = LogLevel.Information,
        Message = "Updated profile for user {UserId}")]
    public static partial void UserProfileUpdated(this ILogger logger, string userId);

    /// <summary>An admin (<paramref name="callerId"/>) changed a user's system role.</summary>
    [LoggerMessage(
        EventId = 10_104,
        Level = LogLevel.Information,
        Message = "User {UserId} role changed to {Role} by {CallerId}")]
    public static partial void UserRoleChanged(this ILogger logger, string userId, string role, string callerId);

    /// <summary>An admin (<paramref name="callerId"/>) deleted a user account.</summary>
    [LoggerMessage(
        EventId = 10_105,
        Level = LogLevel.Information,
        Message = "User {UserId} was deleted by {CallerId}")]
    public static partial void UserDeleted(this ILogger logger, string userId, string callerId);
}
