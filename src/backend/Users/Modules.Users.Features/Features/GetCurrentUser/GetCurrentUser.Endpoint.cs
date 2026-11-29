using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Users.Features.Features.Shared.Responses;
using Modules.Users.Features.Features.Shared.Routes;

namespace Modules.Users.Features.Features.GetCurrentUser;

/// <summary>
/// <c>GET /api/users/me</c> — returns the signed-in user.
/// </summary>
/// <remarks>Takes its input from the token only, so no URL can make it someone else.</remarks>
public sealed class GetCurrentUserEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet(RouteConsts.Me, HandleAsync)
            // No policy: any valid token.
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Get the currently authenticated user.")
            .Produces<UserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal principal,
        IGetCurrentUserHandler handler,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            // Unreachable unless a valid token lacks a user id (a token-creation bug).
            return RequestErrors.NotAuthenticated().ToProblemResult();
        }

        var result = await handler.HandleAsync(userId, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.Ok(result.Value);
    }
}
