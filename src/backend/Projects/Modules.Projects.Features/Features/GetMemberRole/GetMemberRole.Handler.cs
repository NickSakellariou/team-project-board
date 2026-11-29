using Microsoft.EntityFrameworkCore;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Enums;
using Modules.Projects.Domain.Errors;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.GetMemberRole;

/// <summary>Handles "what is this user's role in this project" from other modules.</summary>
internal interface IGetMemberRoleHandler : IHandler
{
    /// <summary>Gets the user's role in the project.</summary>
    Task<Result<ProjectRole>> HandleAsync(Guid projectId, string userId, CancellationToken cancellationToken);
}

/// <summary>
/// Looks up one membership. No endpoint: reached through <c>IProjectModuleApi</c>.
/// </summary>
/// <remarks>Business rule: an unknown project and a non-member are the same answer, <c>Projects.NotFound</c>.</remarks>
internal sealed class GetMemberRoleHandler(ProjectsDbContext dbContext) : IGetMemberRoleHandler
{
    /// <inheritdoc />
    public async Task<Result<ProjectRole>> HandleAsync(
        Guid projectId,
        string userId,
        CancellationToken cancellationToken)
    {
        var role = await dbContext.ProjectMembers
            .AsNoTracking()
            .Where(member => member.ProjectId == projectId && member.UserId == userId)
            // Why nullable: FirstOrDefault of a plain enum would turn "no row" into Member.
            .Select(member => (ProjectRole?)member.Role)
            .FirstOrDefaultAsync(cancellationToken);

        if (role is null)
        {
            return ProjectErrors.NotFound(projectId);
        }

        return role.Value;
    }
}
