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

namespace Modules.Projects.Features.Features.UpdateProject;

/// <summary>The body of an update-project request.</summary>
/// <param name="Name">The new name.</param>
/// <param name="Description">The new description, or null to clear it.</param>
/// <remarks>A full replacement, like every PUT: omitting the description clears it.</remarks>
public sealed record UpdateProjectRequest(string Name, string? Description);

/// <summary>
/// <c>PUT /api/projects/{projectId}</c> — renames or redescribes a project. Owners only.
/// </summary>
public sealed class UpdateProjectEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPut(RouteConsts.Update, HandleAsync)
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Update a project's name and description.")
            .Produces<ProjectResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        Guid projectId,
        [FromBody] UpdateProjectRequest request,
        ClaimsPrincipal principal,
        IValidator<UpdateProjectRequest> validator,
        IUpdateProjectHandler handler,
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
            : Results.Ok(result.Value);
    }
}
