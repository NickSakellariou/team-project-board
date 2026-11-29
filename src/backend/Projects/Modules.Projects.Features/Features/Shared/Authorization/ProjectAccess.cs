using Microsoft.EntityFrameworkCore;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Entities;
using Modules.Projects.Domain.Enums;
using Modules.Projects.Domain.Errors;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.Shared.Authorization;

/// <summary>
/// A project the caller is allowed to act on, and the role that allowed it.
/// </summary>
/// <param name="Project">The project, tracked, with its members loaded.</param>
/// <param name="CallerRole">The caller's role in it.</param>
internal sealed record ProjectAccess(Project Project, ProjectRole CallerRole);

/// <summary>
/// The project-level authorization check every handler that names a project goes through.
/// </summary>
/// <remarks>
/// In handlers, not policies: a project role varies per project, so it can't be a token
/// claim. See ADR-0012.
/// </remarks>
internal static class ProjectAccessQueries
{
    /// <summary>
    /// Loads the project if the caller is a member of it.
    /// </summary>
    /// <returns>The project, or <c>Projects.NotFound</c> if it doesn't exist or they aren't in it.</returns>
    public static async Task<Result<ProjectAccess>> LoadForMemberAsync(
        this ProjectsDbContext dbContext,
        Guid projectId,
        string callerId,
        CancellationToken cancellationToken)
    {
        var project = await dbContext.Projects
            .Include(candidate => candidate.Members)
            .FirstOrDefaultAsync(candidate => candidate.Id == projectId, cancellationToken);

        var callerRole = project?.RoleOf(callerId);

        // Why one error for both: a 403 would confirm to an outsider that the project exists.
        if (project is null || callerRole is null)
        {
            return ProjectErrors.NotFound(projectId);
        }

        return new ProjectAccess(project, callerRole.Value);
    }

    /// <summary>
    /// Loads the project if the caller owns it.
    /// </summary>
    /// <returns>The project, <c>Projects.NotFound</c> for outsiders, or <c>Projects.NotOwner</c> for members.</returns>
    public static async Task<Result<ProjectAccess>> LoadForOwnerAsync(
        this ProjectsDbContext dbContext,
        Guid projectId,
        string callerId,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForMemberAsync(projectId, callerId, cancellationToken);

        if (access.IsError)
        {
            return access;
        }

        return access.Value!.CallerRole == ProjectRole.Owner
            ? access
            : ProjectErrors.NotOwner();
    }
}
