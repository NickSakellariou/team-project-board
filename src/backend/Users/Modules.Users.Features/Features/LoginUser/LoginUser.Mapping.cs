using Modules.Users.Domain.Authentication;

namespace Modules.Users.Features.Features.LoginUser;

/// <summary>
/// Maps the issued tokens to the login response.
/// </summary>
internal static class LoginUserMappingExtensions
{
    /// <summary>Maps a token pair to the response body.</summary>
    public static LoginUserResponse MapToResponse(this AuthenticationTokens tokens) =>
        new(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAtUtc);
}
