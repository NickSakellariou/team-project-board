using Modules.Users.PublicApi.Contracts;

namespace Modules.Users.PublicApi;

/// <summary>
/// The only way another module may ask the Users module a question.
/// </summary>
/// <remarks>
/// Deliberately narrow: every method is a promise to other modules. Returns
/// <see cref="UserSummary"/>, never the <c>User</c> entity.
/// </remarks>
public interface IUserModuleApi
{
    /// <summary>
    /// Determines whether a user with this id exists.
    /// </summary>
    /// <param name="userId">The user id to check.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns><see langword="true"/> if the user exists.</returns>
    Task<bool> UserExistsAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Looks up several users at once.
    /// </summary>
    /// <param name="userIds">The ids to look up.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Summaries of the users that exist; unknown ids are simply absent.</returns>
    /// <remarks>Batched, so listing a board's members is one query, not one per member.</remarks>
    Task<IReadOnlyList<UserSummary>> GetUsersAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken);
}
