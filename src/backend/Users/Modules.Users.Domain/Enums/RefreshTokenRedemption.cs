using Modules.Users.Domain.Entities;

namespace Modules.Users.Domain.Enums;

/// <summary>
/// The verdict on whether a <see cref="RefreshToken"/> may be exchanged for a new token pair.
/// </summary>
/// <remarks>
/// Clients always get <c>Users.InvalidToken</c>; the distinction is for logging and the
/// <see cref="Replayed"/> response.
/// </remarks>
public enum RefreshTokenRedemption
{
    /// <summary>Every rule passed. The token may be redeemed.</summary>
    Allowed,

    /// <summary>
    /// The token was already spent. Either a buggy client or a stolen token being replayed.
    /// </summary>
    Replayed,

    /// <summary>The token was revoked before expiry, by a logout or a detected replay.</summary>
    Invalidated,

    /// <summary>The token is past its expiry.</summary>
    Expired,

    /// <summary>The token was issued alongside a different access token.</summary>
    WrongAccessToken,

    /// <summary>The token belongs to a different user than the one presenting it.</summary>
    WrongUser,
}
