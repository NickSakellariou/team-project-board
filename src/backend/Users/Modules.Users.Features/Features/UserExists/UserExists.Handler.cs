using Microsoft.EntityFrameworkCore;
using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Users.Infrastructure.Database;

namespace Modules.Users.Features.Features.UserExists;

/// <summary>Handles the "is this a real user" question from other modules.</summary>
internal interface IUserExistsHandler : IHandler
{
    /// <summary>Determines whether the user exists.</summary>
    Task<Result<bool>> HandleAsync(string userId, CancellationToken cancellationToken);
}

/// <summary>
/// Answers whether a user id belongs to an account. No endpoint: reached through <c>IUserModuleApi</c>.
/// </summary>
/// <remarks>Business rule: other modules ask before storing a user id, as no FK crosses schemas.</remarks>
internal sealed class UserExistsHandler(UsersDbContext dbContext) : IUserExistsHandler
{
    /// <inheritdoc />
    public async Task<Result<bool>> HandleAsync(string userId, CancellationToken cancellationToken) =>
        // Why AnyAsync: SELECT EXISTS stops at the first match instead of loading a row.
        await dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken);
}
