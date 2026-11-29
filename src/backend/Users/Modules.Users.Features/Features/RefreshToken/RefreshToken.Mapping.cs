using Modules.Users.Domain.Authentication;

namespace Modules.Users.Features.Features.RefreshToken;

/// <summary>
/// Maps the rotated tokens to the refresh response.
/// </summary>
internal static class RefreshTokenMappingExtensions
{
    /// <summary>Maps a token pair to the response body.</summary>
    public static RefreshTokenResponse MapToResponse(this AuthenticationTokens tokens) =>
        new(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAtUtc);
}
