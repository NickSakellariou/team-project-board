using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Modules.Common.Domain.Events;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Errors;
using Modules.Users.Domain.Logging;
using Modules.Users.PublicApi.Events;

namespace Modules.Users.Features.Features.DeleteUser;

/// <summary>Handles user deletion.</summary>
internal interface IDeleteUserHandler : IHandler
{
    /// <summary>Deletes the user, unless they are the caller.</summary>
    Task<Result<Success>> HandleAsync(string userId, string callerId, CancellationToken cancellationToken);
}

/// <summary>
/// Deletes a user account, then tells other modules through <see cref="UserDeletedEvent"/>.
/// </summary>
/// <remarks>Business rule: an admin can't delete their own account (guards the last admin).</remarks>
internal sealed class DeleteUserHandler(
    UserManager<User> userManager,
    IEventPublisher eventPublisher,
    ILogger<DeleteUserHandler> logger) : IDeleteUserHandler
{
    /// <inheritdoc />
    public async Task<Result<Success>> HandleAsync(
        string userId,
        string callerId,
        CancellationToken cancellationToken)
    {
        if (string.Equals(userId, callerId, StringComparison.Ordinal))
        {
            return UserErrors.CannotDeleteSelf();
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return UserErrors.NotFound(userId);
        }

        var deleteResult = await userManager.DeleteAsync(user);
        if (!deleteResult.Succeeded)
        {
            return UserErrors.DeleteFailed(deleteResult.Errors);
        }

        // The user's refresh tokens go with them: the foreign key in
        // RefreshTokenConfiguration cascades, so no token survives to be redeemed.
        logger.UserDeleted(userId, callerId);

        // After the delete, so no module cleans up for an account that still exists.
        await eventPublisher.PublishAsync(new UserDeletedEvent(userId), cancellationToken);

        return Result.Success;
    }
}
