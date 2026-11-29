using Modules.Common.Domain;
using Modules.Users.Domain.Enums;

namespace Modules.Users.Domain.Entities;

/// <summary>
/// A long-lived, single-use token that buys a new access token.
/// </summary>
/// <remarks>
/// <para>
/// JWTs can't be revoked, so they live minutes; this row can be, at the cost of one database
/// read per refresh.
/// </para>
/// <para>
/// Spent tokens are flagged, not deleted, so a replay can be detected. The redemption rules
/// live here so they are testable without a database or server.
/// </para>
/// </remarks>
public sealed class RefreshToken : IAuditableEntity
{
    /// <summary>Gets or sets the token value handed to the client. The primary key.</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the <c>jti</c> of the access token this was issued with, so the two only
    /// work as a pair.
    /// </summary>
    public string JwtId { get; set; } = string.Empty;

    /// <summary>Gets or sets the owning user's id.</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Gets or sets when this token stops being accepted.</summary>
    public DateTime ExpiryDateUtc { get; set; }

    /// <summary>Gets or sets a value indicating whether this token has been redeemed.</summary>
    public bool Used { get; set; }

    /// <summary>Gets or sets a value indicating whether this token was revoked early, e.g. after a replay.</summary>
    public bool Invalidated { get; set; }

    /// <inheritdoc />
    public DateTime CreatedAtUtc { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>
    /// Decides whether this token may be exchanged for a new token pair.
    /// </summary>
    /// <param name="jwtId">The <c>jti</c> of the access token presented alongside it.</param>
    /// <param name="userId">The user id claimed by that access token.</param>
    /// <param name="utcNow">The current UTC time, supplied so expiry is testable.</param>
    /// <returns>
    /// <see cref="RefreshTokenRedemption.Allowed"/>, or the first rule that rejected it.
    /// </returns>
    /// <remarks>
    /// <see cref="Used"/> is checked first: a replay must be reported as one even when the
    /// token is also expired or invalidated.
    /// </remarks>
    public RefreshTokenRedemption CanBeRedeemedBy(string jwtId, string userId, DateTime utcNow)
    {
        if (Used)
        {
            return RefreshTokenRedemption.Replayed;
        }

        if (Invalidated)
        {
            return RefreshTokenRedemption.Invalidated;
        }

        // Why <=: a token expiring exactly now is already spent.
        if (ExpiryDateUtc <= utcNow)
        {
            return RefreshTokenRedemption.Expired;
        }

        if (!string.Equals(JwtId, jwtId, StringComparison.Ordinal))
        {
            return RefreshTokenRedemption.WrongAccessToken;
        }

        if (!string.Equals(UserId, userId, StringComparison.Ordinal))
        {
            return RefreshTokenRedemption.WrongUser;
        }

        return RefreshTokenRedemption.Allowed;
    }

    /// <summary>
    /// Marks this token spent, so redeeming it again is detected as a replay.
    /// </summary>
    public void MarkUsed() => Used = true;
}
