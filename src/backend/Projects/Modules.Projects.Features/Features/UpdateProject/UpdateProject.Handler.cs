using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.UpdateProject;

/// <summary>Handles <see cref="UpdateProjectRequest"/>.</summary>
internal interface IUpdateProjectHandler : IHandler
{
    /// <summary>Applies the update.</summary>
    Task<Result<ProjectResponse>> HandleAsync(
        Guid projectId,
        string callerId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Replaces a project's name and description.
/// </summary>
/// <remarks>Business rule: owners only.</remarks>
internal sealed class UpdateProjectHandler(
    ProjectsDbContext dbContext,
    ILogger<UpdateProjectHandler> logger) : IUpdateProjectHandler
{
    /// <inheritdoc />
    public async Task<Result<ProjectResponse>> HandleAsync(
        Guid projectId,
        string callerId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForOwnerAsync(projectId, callerId, cancellationToken);
        if (access.IsError)
        {
            return Result<ProjectResponse>.FromErrors(access.Errors);
        }

        var (project, callerRole) = access.Value!;

        project.UpdateDetails(request.Name, request.Description);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.ProjectUpdated(project.Id, callerId);

        return project.MapToResponse(callerRole);
    }
}
