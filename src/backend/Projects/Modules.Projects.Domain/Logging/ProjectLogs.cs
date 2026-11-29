using Microsoft.Extensions.Logging;
using Modules.Projects.Domain.Enums;

namespace Modules.Projects.Domain.Logging;

/// <summary>
/// Every log event the Projects module can emit.
/// </summary>
/// <remarks>
/// In Domain so Features and Infrastructure can both log. Ids are permanent and never
/// reused; see <c>docs/log-event-ids.md</c> and the <c>adding-a-log</c> skill. Ids only,
/// never project names: they are user content.
/// </remarks>
public static partial class ProjectLogs
{
    /// <summary>The first event id reserved for this catalogue.</summary>
    public const int EventIdRangeStart = 11_000;

    /// <summary>The last event id reserved for this catalogue.</summary>
    public const int EventIdRangeEnd = 11_999;

    // Project lifecycle: 11000-11099

    /// <summary>A project was created; <paramref name="callerId"/> is its first owner.</summary>
    [LoggerMessage(
        EventId = 11_000,
        Level = LogLevel.Information,
        Message = "Project {ProjectId} created by {CallerId}")]
    public static partial void ProjectCreated(this ILogger logger, Guid projectId, string callerId);

    /// <summary>An owner changed a project's details.</summary>
    [LoggerMessage(
        EventId = 11_001,
        Level = LogLevel.Information,
        Message = "Project {ProjectId} updated by {CallerId}")]
    public static partial void ProjectUpdated(this ILogger logger, Guid projectId, string callerId);

    /// <summary>An owner deleted a project, and with it every membership.</summary>
    [LoggerMessage(
        EventId = 11_002,
        Level = LogLevel.Information,
        Message = "Project {ProjectId} deleted by {CallerId}")]
    public static partial void ProjectDeleted(this ILogger logger, Guid projectId, string callerId);

    /// <summary>A project was deleted because its only member's account was deleted.</summary>
    [LoggerMessage(
        EventId = 11_003,
        Level = LogLevel.Information,
        Message = "Deleted project {ProjectId}: its only member, {MemberId}, had their account deleted")]
    public static partial void EmptyProjectDeleted(this ILogger logger, Guid projectId, string memberId);

    // Membership: 11100-11199

    /// <summary>An owner added a user to a project.</summary>
    [LoggerMessage(
        EventId = 11_100,
        Level = LogLevel.Information,
        Message = "User {MemberId} added to project {ProjectId} as {Role} by {CallerId}")]
    public static partial void MemberAdded(
        this ILogger logger,
        string memberId,
        Guid projectId,
        ProjectRole role,
        string callerId);

    /// <summary>A member left, or an owner removed them; the two ids match when they left.</summary>
    [LoggerMessage(
        EventId = 11_101,
        Level = LogLevel.Information,
        Message = "User {MemberId} removed from project {ProjectId} by {CallerId}")]
    public static partial void MemberRemoved(this ILogger logger, string memberId, Guid projectId, string callerId);

    /// <summary>An owner changed a member's project role.</summary>
    [LoggerMessage(
        EventId = 11_102,
        Level = LogLevel.Information,
        Message = "User {MemberId} in project {ProjectId} changed to {Role} by {CallerId}")]
    public static partial void MemberRoleChanged(
        this ILogger logger,
        string memberId,
        Guid projectId,
        ProjectRole role,
        string callerId);

    /// <summary>A member was removed from a project because their account was deleted.</summary>
    [LoggerMessage(
        EventId = 11_103,
        Level = LogLevel.Information,
        Message = "Removed deleted user {MemberId} from project {ProjectId}")]
    public static partial void DeletedUserRemoved(this ILogger logger, string memberId, Guid projectId);

    /// <summary>A member became owner because the last owner's account was deleted.</summary>
    /// <remarks>Warning: ownership changed without anyone choosing it, which someone may want to review.</remarks>
    [LoggerMessage(
        EventId = 11_104,
        Level = LogLevel.Warning,
        Message = "Promoted {MemberId} to Owner of project {ProjectId}: its last owner's account was deleted")]
    public static partial void OwnerPromotedAfterUserDeletion(this ILogger logger, string memberId, Guid projectId);
}
