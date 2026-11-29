using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Logging;
using Modules.Users.Domain.Policies;
using Modules.Users.Features.Features.Shared.Responses;

namespace Modules.Users.Features.Features.RegisterUser;

/// <summary>Handles <see cref="RegisterUserRequest"/>.</summary>
internal interface IRegisterUserHandler : IHandler
{
    /// <summary>Creates the account.</summary>
    Task<Result<UserResponse>> HandleAsync(RegisterUserRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Creates a user account and grants it the default <see cref="SystemRoles.User"/> role.
/// </summary>
/// <remarks>
/// Business rule: one account per email, and every new account is an ordinary user; only an
/// admin grants Admin.
/// </remarks>
internal sealed class RegisterUserHandler(
    UserManager<User> userManager,
    ILogger<RegisterUserHandler> logger) : IRegisterUserHandler
{
    /// <inheritdoc />
    public async Task<Result<UserResponse>> HandleAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = request.MapToUser();

        // Also hashes the password and enforces unique email and the password policy.
        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            logger.RegistrationRejected(
                request.Email,
                string.Join(", ", createResult.Errors.Select(error => error.Code)));

            return UserErrors.RegistrationFailed(createResult.Errors);
        }

        var roleResult = await userManager.AddToRoleAsync(user, SystemRoles.User);
        if (!roleResult.Succeeded)
        {
            // Compensating delete keeps registration all-or-nothing. (UserManager saves on
            // its own, so a transaction isn't simple; this only fires if seeding failed.)
            await userManager.DeleteAsync(user);

            logger.DefaultRoleAssignmentFailed(user.Id);

            return UserErrors.RegistrationFailed(roleResult.Errors);
        }

        logger.UserRegistered(user.Id);

        return user.MapToResponse([SystemRoles.User]);
    }
}
