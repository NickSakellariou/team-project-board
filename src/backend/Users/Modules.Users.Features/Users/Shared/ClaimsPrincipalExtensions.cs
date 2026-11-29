using System.Security.Claims;

namespace Modules.Users.Features.Users.Shared;

/// <summary>
/// Reads our own claims off the authenticated caller.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>The claim type carrying the user id. Matches what the token is built with.</summary>
    private const string UserIdClaimType = "userid";

    /// <summary>
    /// Gets the caller's user id, or <see langword="null"/> if the request is unauthenticated.
    /// </summary>
    /// <param name="principal">The caller, from <c>HttpContext.User</c>.</param>
    /// <returns>The user id, or null.</returns>
    /// <remarks>
    /// Our <c>userid</c> claim first; falls back to <see cref="ClaimTypes.NameIdentifier"/>,
    /// where the JWT handler remaps <c>sub</c>.
    /// </remarks>
    public static string? GetUserId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        return principal.FindFirstValue(UserIdClaimType)
               ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}
