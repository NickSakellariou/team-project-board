using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Features.Features.Shared.Routes;

namespace Modules.Projects.Features.Features.ListProjects;

/// <summary>
/// <c>GET /api/projects</c> — lists the projects the caller belongs to.
/// </summary>
/// <remarks>Takes its input from the token only, so no one can list someone else's projects.</remarks>
public sealed class ListProjectsEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet(RouteConsts.List, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("List the projects the caller is a member of.")
            .Produces<IReadOnlyList<ProjectResponse>>();
    }

    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal principal,
        IListProjectsHandler handler,
        CancellationToken cancellationToken)
    {
        var callerId = principal.GetUserId();
        if (string.IsNullOrEmpty(callerId))
        {
            return RequestErrors.NotAuthenticated().ToProblemResult();
        }

        var result = await handler.HandleAsync(callerId, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.Ok(result.Value);
    }
}
