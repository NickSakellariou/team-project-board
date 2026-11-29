using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Features.Features.Shared.Routes;

namespace Modules.Projects.Features.Features.GetProjectById;

/// <summary>
/// <c>GET /api/projects/{projectId}</c> — returns one project. Members only.
/// </summary>
public sealed class GetProjectByIdEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet(RouteConsts.GetById, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Get a project the caller is a member of.")
            .Produces<ProjectResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid projectId,
        ClaimsPrincipal principal,
        IGetProjectByIdHandler handler,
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
            : Results.Ok(result.Value);
    }
}
