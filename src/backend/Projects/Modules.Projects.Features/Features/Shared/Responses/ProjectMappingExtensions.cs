using Modules.Projects.Domain.Entities;
using Modules.Projects.Domain.Enums;
using Modules.Users.PublicApi.Contracts;

namespace Modules.Projects.Features.Features.Shared.Responses;

/// <summary>
/// Maps projects and memberships to the shapes this module's endpoints return.
/// </summary>
/// <remarks>Shared, as several slices return each; slice-only mapping lives in its <c>.Mapping.cs</c>.</remarks>
internal static class ProjectMappingExtensions
{
    /// <summary>Maps a project, as seen by a caller with the given role.</summary>
    public static ProjectResponse MapToResponse(this Project project, ProjectRole callerRole) =>
        new(project.Id, project.Name, project.Description, callerRole, project.CreatedAtUtc);

    /// <summary>Combines a membership with the user it belongs to.</summary>
    public static ProjectMemberResponse MapToResponse(this ProjectMember member, UserSummary user) =>
        new(member.UserId, user.Email, user.DisplayName, member.Role, member.CreatedAtUtc);
}
