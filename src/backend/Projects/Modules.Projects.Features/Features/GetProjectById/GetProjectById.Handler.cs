using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.GetProjectById;

/// <summary>Handles the "fetch a project" query.</summary>
internal interface IGetProjectByIdHandler : IHandler
{
    /// <summary>Loads one project, if the caller may see it.</summary>
    Task<Result<ProjectResponse>> HandleAsync(Guid projectId, string callerId, CancellationToken cancellationToken);
}

/// <summary>
/// Returns one project.
/// </summary>
/// <remarks>Business rule: members only; to anyone else the project does not exist.</remarks>
internal sealed class GetProjectByIdHandler(ProjectsDbContext dbContext) : IGetProjectByIdHandler
{
    /// <inheritdoc />
    public async Task<Result<ProjectResponse>> HandleAsync(
        Guid projectId,
        string callerId,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForMemberAsync(projectId, callerId, cancellationToken);
        if (access.IsError)
        {
            return Result<ProjectResponse>.FromErrors(access.Errors);
        }

        var (project, callerRole) = access.Value!;

        return project.MapToResponse(callerRole);
    }
}
