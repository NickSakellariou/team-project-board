using Microsoft.EntityFrameworkCore;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Users.Infrastructure.Database;
using Modules.Users.PublicApi.Contracts;

namespace Modules.Users.Features.Features.GetUsers;

/// <summary>Handles batched user lookups from other modules.</summary>
internal interface IGetUsersHandler : IHandler
{
    /// <summary>Looks up the users that exist among the ids.</summary>
    Task<Result<IReadOnlyList<UserSummary>>> HandleAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken);
}

/// <summary>
/// Returns summaries of several users at once. No endpoint: reached through <c>IUserModuleApi</c>.
/// </summary>
/// <remarks>Business rule: unknown ids are simply absent, and only the <see cref="UserSummary"/> fields leave the module.</remarks>
internal sealed class GetUsersHandler(UsersDbContext dbContext) : IGetUsersHandler
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<UserSummary>>> HandleAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        if (userIds.Count == 0)
        {
            // Why guard: EF would still make a round trip for `WHERE id IN ()`.
            return Result<IReadOnlyList<UserSummary>>.FromValue([]);
        }

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            // Projected in SQL, so the password hash never leaves the database.
            .Select(user => new UserSummary(user.Id, user.Email!, user.DisplayName))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<UserSummary>>.FromValue(users);
    }
}
