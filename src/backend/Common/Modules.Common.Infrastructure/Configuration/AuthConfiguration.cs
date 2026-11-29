namespace Modules.Common.Infrastructure.Configuration;

/// <summary>
/// JWT settings, bound from the <c>AuthConfiguration</c> section of appsettings.
/// </summary>
public sealed class AuthConfiguration
{
    /// <summary>Gets or sets the secret used to sign tokens.</summary>
    /// <remarks>Anyone holding it can mint trusted tokens: keep it out of committed config.</remarks>
    public string Key { get; set; } = string.Empty;

    /// <summary>Gets or sets who issued the token; checked on every request.</summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>Gets or sets who the token is for; checked on every request.</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Gets or sets how long an access token stays valid, in minutes.</summary>
    /// <remarks>Short, because a JWT can't be revoked: this is how long a stolen one works.</remarks>
    public int AccessTokenMinutes { get; set; } = 15;

    /// <summary>Gets or sets how long a refresh token stays valid, in days.</summary>
    public int RefreshTokenDays { get; set; } = 7;
}
