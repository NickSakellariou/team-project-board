using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.DeleteProject;

/// <summary>Handles project deletion.</summary>
internal interface IDeleteProjectHandler : IHandler
{
    /// <summary>Deletes the project, if the caller owns it.</summary>
    Task<Result<Success>> HandleAsync(Guid projectId, string callerId, CancellationToken cancellationToken);
}

/// <summary>
/// Deletes a project and every membership of it.
/// </summary>
/// <remarks>Business rule: owners only.</remarks>
internal sealed class DeleteProjectHandler(
    ProjectsDbContext dbContext,
    ILogger<DeleteProjectHandler> logger) : IDeleteProjectHandler
{
    /// <inheritdoc />
    public async Task<Result<Success>> HandleAsync(
        Guid projectId,
        string callerId,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForOwnerAsync(projectId, callerId, cancellationToken);
        if (access.IsError)
        {
            return Result<Success>.FromErrors(access.Errors);
        }

        // Memberships go too: the foreign key in ProjectConfiguration cascades.
        dbContext.Projects.Remove(access.Value!.Project);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.ProjectDeleted(projectId, callerId);

        return Result.Success;
    }
}
