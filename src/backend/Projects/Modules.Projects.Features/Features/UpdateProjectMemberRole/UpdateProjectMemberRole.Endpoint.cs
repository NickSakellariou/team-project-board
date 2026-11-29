using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Projects.Features.Features.Shared.Routes;

namespace Modules.Projects.Features.Features.UpdateProjectMemberRole;

/// <summary>The body of a member role change.</summary>
/// <param name="Role">The new project role: <c>Owner</c> or <c>Member</c>.</param>
public sealed record UpdateProjectMemberRoleRequest(string Role);

/// <summary>
/// <c>PUT /api/projects/{projectId}/members/{userId}/role</c> — changes a member's role. Owners only.
/// </summary>
public sealed class UpdateProjectMemberRoleEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPut(RouteConsts.MemberRole, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Change a member's project role.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid projectId,
        string userId,
        [FromBody] UpdateProjectMemberRoleRequest request,
        ClaimsPrincipal principal,
        IValidator<UpdateProjectMemberRoleRequest> validator,
        IUpdateProjectMemberRoleHandler handler,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        var callerId = principal.GetUserId();
        if (string.IsNullOrEmpty(callerId))
        {
            return RequestErrors.NotAuthenticated().ToProblemResult();
        }

        var result = await handler.HandleAsync(projectId, userId, callerId, request, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.NoContent();
    }
}
