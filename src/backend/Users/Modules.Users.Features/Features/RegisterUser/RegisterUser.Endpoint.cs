using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Users.Features.Features.Shared.Responses;
using Modules.Users.Features.Features.Shared.Routes;

namespace Modules.Users.Features.Features.RegisterUser;

/// <summary>
/// The body of a registration request.
/// </summary>
/// <param name="Email">The email address, which also becomes the username.</param>
/// <param name="Password">The plaintext password. Hashed immediately and never stored.</param>
/// <param name="DisplayName">The name to show in the UI.</param>
public sealed record RegisterUserRequest(string Email, string Password, string DisplayName);

/// <summary>
/// <c>POST /api/users/register</c> — creates an account.
/// </summary>
public sealed class RegisterUserEndpoint : IApiEndpoint
{
    /// <inheritdoc />
    public void MapEndpoint(WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost(RouteConsts.Register, HandleAsync)
            // You can't be signed in before you have an account.
            .AllowAnonymous()
            .WithTags(RouteConsts.Tag)
            .WithSummary("Register a new user account.")
            // Response types feed the OpenAPI document.
            .Produces<UserResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    // Everything but the body is inferred from DI.
    private static async Task<IResult> HandleAsync(
        [FromBody] RegisterUserRequest request,
        IValidator<RegisterUserRequest> validator,
        IRegisterUserHandler handler,
        CancellationToken cancellationToken)
    {
        // Shape checks here; rules needing the database (e.g. email taken) in the handler.
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        var result = await handler.HandleAsync(request, cancellationToken);

        return result.IsError
            ? result.Errors.ToProblem()
            : Results.Created($"/api/users/{result.Value!.Id}", result.Value);
    }
}
