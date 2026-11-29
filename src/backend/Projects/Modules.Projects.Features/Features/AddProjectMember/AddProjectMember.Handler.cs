using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Errors;
using Modules.Projects.Domain.Logging;
using Modules.Projects.Features.Features.Shared.Authorization;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Infrastructure.Database;
using Modules.Users.PublicApi;

namespace Modules.Projects.Features.Features.AddProjectMember;

/// <summary>Handles <see cref="AddProjectMemberRequest"/>.</summary>
internal interface IAddProjectMemberHandler : IHandler
{
    /// <summary>Adds the user to the project.</summary>
    Task<Result<ProjectMemberResponse>> HandleAsync(
        Guid projectId,
        string callerId,
        AddProjectMemberRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Adds a user to a project with the requested role.
/// </summary>
/// <remarks>Business rule: owners only, and only users that exist and aren't already members.</remarks>
internal sealed class AddProjectMemberHandler(
    ProjectsDbContext dbContext,
    IUserModuleApi userModuleApi,
    ILogger<AddProjectMemberHandler> logger) : IAddProjectMemberHandler
{
    /// <inheritdoc />
    public async Task<Result<ProjectMemberResponse>> HandleAsync(
        Guid projectId,
        string callerId,
        AddProjectMemberRequest request,
        CancellationToken cancellationToken)
    {
        var access = await dbContext.LoadForOwnerAsync(projectId, callerId, cancellationToken);
        if (access.IsError)
        {
            return Result<ProjectMemberResponse>.FromErrors(access.Errors);
        }

        // Why ask Users: there's no FK across schemas to refuse an unknown id (ADR-0007).
        var users = await userModuleApi.GetUsersAsync([request.UserId], cancellationToken);
        if (users.Count == 0)
        {
            return ProjectErrors.UserNotFound(request.UserId);
        }

        var role = ProjectRoleNames.Parse(request.Role);

        var added = access.Value!.Project.AddMember(request.UserId, role);
        if (added.IsError)
        {
            return Result<ProjectMemberResponse>.FromErrors(added.Errors);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.MemberAdded(request.UserId, projectId, role, callerId);

        // After saving, so JoinedAtUtc carries the timestamp the interceptor stamped.
        return added.Value!.MapToResponse(users[0]);
    }
}
