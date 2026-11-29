using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.RemoveProjectMember;

/// <summary>Handles removing a member.</summary>
internal interface IRemoveProjectMemberHandler : IHandler
{
    /// <summary>Removes the member, if the caller may.</summary>
    Task<Result<Success>> HandleAsync(
        Guid projectId,
        string userId,
        string callerId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Removes a user from a project.
/// </summary>
/// <remarks>
/// Business rule: owners remove anyone; any member may remove themselves. Never the last owner.
/// </remarks>
internal sealed class RemoveProjectMemberHandler(
    ProjectsDbContext dbContext,
    ILogger<RemoveProjectMemberHandler> logger) : IRemoveProjectMemberHandler
{
    /// <inheritdoc />
    public async Task<Result<Success>> HandleAsync(
        Guid projectId,
        string userId,
        string callerId,
        CancellationToken cancellationToken)
    {
        var isLeaving = string.Equals(userId, callerId, StringComparison.Ordinal);

        var access = isLeaving
            ? await dbContext.LoadForMemberAsync(projectId, callerId, cancellationToken)
            : await dbContext.LoadForOwnerAsync(projectId, callerId, cancellationToken);

        if (access.IsError)
        {
            return Result<Success>.FromErrors(access.Errors);
        }

        var removed = access.Value!.Project.RemoveMember(userId);
        if (removed.IsError)
        {
            return removed;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.MemberRemoved(userId, projectId, callerId);

        return Result.Success;
    }
}
