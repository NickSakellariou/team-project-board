using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Logging;
using Modules.Users.Domain.Users;
using Modules.Users.Features.Users.Shared;

namespace Modules.Users.Features.Users.UpdateUserRole;

/// <summary>Handles <see cref="UpdateUserRoleRequest"/>.</summary>
internal interface IUpdateUserRoleHandler : IHandler
{
    /// <summary>Replaces the user's system role.</summary>
    Task<Result<UserResponse>> HandleAsync(
        string userId,
        string callerId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Replaces a user's system role with the requested one.
/// </summary>
/// <remarks>
/// Business rule: exactly one system role per user, and an admin can't change their own.
/// </remarks>
internal sealed class UpdateUserRoleHandler(
    UserManager<User> userManager,
    RoleManager<Role> roleManager,
    ILogger<UpdateUserRoleHandler> logger) : IUpdateUserRoleHandler
{
    /// <inheritdoc />
    public async Task<Result<UserResponse>> HandleAsync(
        string userId,
        string callerId,
        UpdateUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(userId, callerId, StringComparison.Ordinal))
        {
            return UserErrors.CannotChangeOwnRole();
        }

        if (!await roleManager.RoleExistsAsync(request.Role))
        {
            return UserErrors.RoleNotFound(request.Role);
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return UserErrors.NotFound(userId);
        }

        var currentRoles = await userManager.GetRolesAsync(user);

        // Remove then add: two roles would grant the union of their claims.
        if (currentRoles.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return UserErrors.RoleUpdateFailed(removeResult.Errors);
            }
        }

        var addResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded)
        {
            return UserErrors.RoleUpdateFailed(addResult.Errors);
        }

        // Takes effect at their next access token; the current one keeps the old permissions.
        logger.UserRoleChanged(userId, request.Role, callerId);

        return new UserResponse(user.Id, user.Email!, user.DisplayName, [request.Role]);
    }
}
