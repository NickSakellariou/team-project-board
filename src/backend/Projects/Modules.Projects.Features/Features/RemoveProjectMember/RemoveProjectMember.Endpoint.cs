using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Projects.Features.Features.Shared.Routes;

namespace Modules.Projects.Features.Features.RemoveProjectMember;

/// <summary>
/// <c>DELETE /api/projects/{projectId}/members/{userId}</c> — removes a member.
/// Owners, or the member themselves to leave.
/// </summary>
public sealed class RemoveProjectMemberEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapDelete(RouteConsts.Member, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Remove a member from a project, or leave it.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid projectId,
        string userId,
        ClaimsPrincipal principal,
        IRemoveProjectMemberHandler handler,
        CancellationToken cancellationToken)
    {
        var callerId = principal.GetUserId();
        if (string.IsNullOrEmpty(callerId))
        {
            return RequestErrors.NotAuthenticated().ToProblemResult();
        }

        var result = await handler.HandleAsync(projectId, userId, callerId, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.NoContent();
    }
}
