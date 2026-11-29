using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Projects.Features.Features.Shared.Routes;

namespace Modules.Projects.Features.Features.DeleteProject;

/// <summary>
/// <c>DELETE /api/projects/{projectId}</c> — removes a project and its memberships. Owners only.
/// </summary>
public sealed class DeleteProjectEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapDelete(RouteConsts.Delete, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Delete a project.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid projectId,
        ClaimsPrincipal principal,
        IDeleteProjectHandler handler,
        CancellationToken cancellationToken)
    {
        var callerId = principal.GetUserId();
        if (string.IsNullOrEmpty(callerId))
        {
            return RequestErrors.NotAuthenticated().ToProblemResult();
        }

        var result = await handler.HandleAsync(projectId, callerId, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.NoContent();
    }
}
