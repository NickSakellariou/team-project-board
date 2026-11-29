using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.UpdateProjectMemberRole;

/// <summary>Handles <see cref="UpdateProjectMemberRoleRequest"/>.</summary>
internal interface IUpdateProjectMemberRoleHandler : IHandler
{
    /// <summary>Changes the member's role.</summary>
    Task<Result<Success>> HandleAsync(
        Guid projectId,
        string userId,
        string callerId,
        UpdateProjectMemberRoleRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Promotes a member to owner, or demotes an owner to member.
/// </summary>
/// <remarks>Business rule: owners only, and never demoting the last owner.</remarks>
internal sealed class UpdateProjectMemberRoleHandler(
    ProjectsDbContext dbContext,
    ILogger<UpdateProjectMemberRoleHandler> logger) : IUpdateProjectMemberRoleHandler
{
    /// <inheritdoc />
    public async Task<Result<Success>> HandleAsync(
        Guid projectId,
        string userId,
        string callerId,
        UpdateProjectMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForOwnerAsync(projectId, callerId, cancellationToken);
        if (access.IsError)
        {
            return Result<Success>.FromErrors(access.Errors);
        }

        var role = ProjectRoleNames.Parse(request.Role);

        var changed = access.Value!.Project.ChangeMemberRole(userId, role);
        if (changed.IsError)
        {
            return Result<Success>.FromErrors(changed.Errors);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.MemberRoleChanged(userId, projectId, role, callerId);

        return Result.Success;
    }
}
