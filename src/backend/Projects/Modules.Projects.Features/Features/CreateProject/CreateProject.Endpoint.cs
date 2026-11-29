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

namespace Modules.Projects.Features.Features.CreateProject;

/// <summary>The body of a create-project request.</summary>
/// <param name="Name">The project's name.</param>
/// <param name="Description">An optional description.</param>
public sealed record CreateProjectRequest(string Name, string? Description);

/// <summary>
/// <c>POST /api/projects</c> — creates a project owned by the caller.
/// </summary>
public sealed class CreateProjectEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost(RouteConsts.Create, HandleAsync)
            // Any signed-in user may start a project.
            .RequireAuthorization()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Create a project. The caller becomes its owner.")
            .Produces<ProjectResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();
    }

    private static async Task<IResult> HandleAsync(
        [FromBody] CreateProjectRequest request,
        ClaimsPrincipal principal,
        IValidator<CreateProjectRequest> validator,
        ICreateProjectHandler handler,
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

        var result = await handler.HandleAsync(request, callerId, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.Created($"/api/projects/{result.Value!.Id}", result.Value);
    }
}
