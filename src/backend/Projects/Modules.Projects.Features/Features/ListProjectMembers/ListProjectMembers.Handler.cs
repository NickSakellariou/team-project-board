using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Infrastructure.Database;
using Modules.Users.PublicApi;

namespace Modules.Projects.Features.Features.ListProjectMembers;

/// <summary>Handles the "who is in this project" query.</summary>
internal interface IListProjectMembersHandler : IHandler
{
    /// <summary>Lists the project's members, if the caller is one of them.</summary>
    Task<Result<IReadOnlyList<ProjectMemberResponse>>> HandleAsync(
        Guid projectId,
        string callerId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Lists a project's members with their names, owners first.
/// </summary>
/// <remarks>Business rule: members only. Names come from the Users module in one batched call.</remarks>
internal sealed class ListProjectMembersHandler(
    ProjectsDbContext dbContext,
    IUserModuleApi userModuleApi) : IListProjectMembersHandler
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ProjectMemberResponse>>> HandleAsync(
        Guid projectId,
        string callerId,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForMemberAsync(projectId, callerId, cancellationToken);
        if (access.IsError)
        {
            return Result<IReadOnlyList<ProjectMemberResponse>>.FromErrors(access.Errors);
        }

        var members = access.Value!.Project.Members;

        var users = await userModuleApi.GetUsersAsync(
            [.. members.Select(member => member.UserId)],
            cancellationToken);

        var usersById = users.ToDictionary(user => user.Id, StringComparer.Ordinal);

        // Why skip: no FK across schemas, so a deleted account can leave a membership
        // behind until user-deletion events exist. It has no name to show.
        var response = members
            .Where(member => usersById.ContainsKey(member.UserId))
            .Select(member => member.MapToResponse(usersById[member.UserId]))
            .OrderByDescending(member => member.Role)
            .ThenBy(member => member.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Result<IReadOnlyList<ProjectMemberResponse>>.FromValue(response);
    }
}
