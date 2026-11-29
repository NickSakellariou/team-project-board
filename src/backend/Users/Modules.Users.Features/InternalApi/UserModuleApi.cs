using Modules.Users.Features.Features.GetUsers;
using Modules.Users.Features.Features.UserExists;
using Modules.Users.PublicApi;
using Modules.Users.PublicApi.Contracts;

namespace Modules.Users.Features.InternalApi;

/// <summary>
/// Implements <see cref="IUserModuleApi"/> for in-process callers.
/// </summary>
/// <remarks>
/// A facade: each method is a handler-only slice, so cross-module calls are built like HTTP
/// ones. Internal: other modules see only the interface.
/// </remarks>
internal sealed class UserModuleApi(
    IUserExistsHandler userExistsHandler,
    IGetUsersHandler getUsersHandler) : IUserModuleApi
{
    /// <inheritdoc />
    public async Task<bool> UserExistsAsync(string userId, CancellationToken cancellationToken) =>
        (await userExistsHandler.HandleAsync(userId, cancellationToken)).Value;

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken) =>
        (await getUsersHandler.HandleAsync(userIds, cancellationToken)).Value!;
}
