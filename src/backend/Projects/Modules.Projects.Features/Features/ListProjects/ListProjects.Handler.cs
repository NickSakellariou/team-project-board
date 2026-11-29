using Microsoft.EntityFrameworkCore;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Features.Features.ListProjects;

/// <summary>Handles the "my projects" query.</summary>
internal interface IListProjectsHandler : IHandler
{
    /// <summary>Lists the caller's projects.</summary>
    Task<Result<IReadOnlyList<ProjectResponse>>> HandleAsync(string callerId, CancellationToken cancellationToken);
}

/// <summary>
/// Lists every project the caller is a member of, with their role in each, by name.
/// </summary>
/// <remarks>Business rule: membership is the only way to see a project; admins included.</remarks>
internal sealed class ListProjectsHandler(ProjectsDbContext dbContext) : IListProjectsHandler
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProjectResponse>>> HandleAsync(
        string callerId,
        CancellationToken cancellationToken)
    {
        // One query, starting from the caller's memberships (indexed on user_id).
        var projects = await (
                from member in dbContext.ProjectMembers.AsNoTracking()
                where member.UserId == callerId
                join project in dbContext.Projects.AsNoTracking() on member.ProjectId equals project.Id
                orderby project.Name
                select new ProjectResponse(
                    project.Id,
                    project.Name,
                    project.Description,
                    member.Role,
                    project.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        // Why FromValue: C# won't apply the implicit conversion via the interface type.
        return Result<IReadOnlyList<ProjectResponse>>.FromValue(projects);
    }
}
