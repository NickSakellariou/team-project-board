using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Errors;
using Modules.Users.Domain.Policies;
using Modules.Users.Features.Features.Shared.Responses;
using Modules.Users.Features.Features.Shared.Routes;

namespace Modules.Users.Features.Features.UpdateUserRole;

/// <summary>The body of a role change.</summary>
/// <param name="Role">The system role to grant. Replaces any existing role.</param>
public sealed record UpdateUserRoleRequest(string Role);

/// <summary>
/// <c>PUT /api/users/{userId}/role</c> — changes a user's system role.
/// Requires <c>users:update</c>.
/// </summary>
/// <remarks>Separate from <c>UpdateUser</c>: privilege changes are audited and authorized on their own.</remarks>
public sealed class UpdateUserRoleEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPut(RouteConsts.UpdateRole, HandleAsync)
            .RequireAuthorization(UserPolicyConsts.Update)
            .WithTags(RouteConsts.Tag)
            .WithSummary("Change a user's system role.")
            .Produces<UserResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> HandleAsync(
        string userId,
        [FromBody] UpdateUserRoleRequest request,
        ClaimsPrincipal principal,
        IValidator<UpdateUserRoleRequest> validator,
        IUpdateUserRoleHandler handler,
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

        var result = await handler.HandleAsync(userId, callerId, request, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.Ok(result.Value);
    }
}
