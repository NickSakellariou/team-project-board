using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Projects.Features.Features.Shared.Responses;
using Modules.Projects.Features.Features.Shared.Routes;

namespace Modules.Projects.Features.Features.AddProjectMember;

/// <summary>The body of an add-member request.</summary>
/// <param name="UserId">The user to add.</param>
/// <param name="Role">Their project role: <c>Owner</c> or <c>Member</c>.</param>
/// <remarks>Role is a string, validated, so a typo is a clear 400 rather than a JSON binding error.</remarks>
public sealed record AddProjectMemberRequest(string UserId, string Role);

/// <summary>
/// <c>POST /api/projects/{projectId}/members</c> — adds a user to a project. Owners only.
/// </summary>
public sealed class AddProjectMemberEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost(RouteConsts.Members, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Add a user to a project.")
            .Produces<ProjectMemberResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> HandleAsync(
        Guid projectId,
        [FromBody] AddProjectMemberRequest request,
        ClaimsPrincipal principal,
        IValidator<AddProjectMemberRequest> validator,
        IAddProjectMemberHandler handler,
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

        var result = await handler.HandleAsync(projectId, callerId, request, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.Created($"/api/projects/{projectId}/members", result.Value);
    }
}
