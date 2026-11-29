using Modules.Common.Domain.Results;

namespace Modules.Users.Domain.Authentication;

/// <summary>
/// Issues and renews the token pair a client authenticates with.
/// </summary>
/// <remarks>
/// Declared in Domain, implemented in Infrastructure, so handlers never see JWT details.
/// </remarks>
public interface IAuthenticationService
{
    /// <summary>
    /// Verifies credentials and issues a new token pair.
    /// </summary>
    /// <param name="email">The email address to sign in with.</param>
    /// <param name="password">The plaintext password, verified against the stored hash.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A token pair, or an error if the credentials are wrong or the account is locked.</returns>
    Task<Result<AuthenticationTokens>> LoginAsync(string email, string password, CancellationToken cancellationToken);

    /// <summary>
    /// Exchanges an expired access token and its refresh token for a fresh pair.
    /// </summary>
    /// <param name="accessToken">The expired access token. Its signature is still checked.</param>
    /// <param name="refreshToken">The refresh token issued alongside it.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A new token pair, or an error if either token is invalid, used or expired.</returns>
    Task<Result<AuthenticationTokens>> RefreshAsync(string accessToken, string refreshToken, CancellationToken cancellationToken);
}
