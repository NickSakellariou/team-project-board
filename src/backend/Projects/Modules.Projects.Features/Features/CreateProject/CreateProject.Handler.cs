using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Enums;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.CreateProject;

/// <summary>Handles <see cref="CreateProjectRequest"/>.</summary>
internal interface ICreateProjectHandler : IHandler
{
    /// <summary>Creates the project.</summary>
    Task<Result<ProjectResponse>> HandleAsync(
        CreateProjectRequest request,
        string callerId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Creates a project.
/// </summary>
/// <remarks>Business rule: the creator becomes its first owner.</remarks>
internal sealed class CreateProjectHandler(
    ProjectsDbContext dbContext,
    ILogger<CreateProjectHandler> logger) : ICreateProjectHandler
{
    /// <inheritdoc />
    public async Task<Result<ProjectResponse>> HandleAsync(
        CreateProjectRequest request,
        string callerId,
        CancellationToken cancellationToken)
    {
        var project = request.MapToProject(callerId);

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.ProjectCreated(project.Id, callerId);

        return project.MapToResponse(ProjectRole.Owner);
    }
}
