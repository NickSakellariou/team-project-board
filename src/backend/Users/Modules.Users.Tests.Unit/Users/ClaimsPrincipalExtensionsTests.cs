using System.Security.Claims;
using Modules.Users.Features.Users.Shared;

namespace Modules.Users.Tests.Unit.Users;

/// <summary>
/// Covers <see cref="ClaimsPrincipalExtensions"/>.
/// </summary>
/// <remarks>Every authenticated endpoint depends on it; a break looks like an expired session everywhere.</remarks>
public class ClaimsPrincipalExtensionsTests
{
    private const string UserIdClaimType = "userid";

    [Fact]
    public void GetUserId_ReturnsIt_WithOurOwnClaim()
    {
        var principal = APrincipalWith(new Claim(UserIdClaimType, "user-1"));

        Assert.Equal("user-1", principal.GetUserId());
    }

    [Fact]
    public void GetUserId_FallsBackToIt_WithOnlyTheRemappedClaim()
    {
        // What a token carries once the JWT handler has rewritten `sub` into the long
        // WS-Federation URI. Without the fallback, every request would be unauthenticated.
        var principal = APrincipalWith(new Claim(ClaimTypes.NameIdentifier, "user-1"));

        Assert.Equal("user-1", principal.GetUserId());
    }

    [Fact]
    public void GetUserId_PrefersOurOwn_WithBothClaims()
    {
        var principal = APrincipalWith(
            new Claim(ClaimTypes.NameIdentifier, "remapped-id"),
            new Claim(UserIdClaimType, "our-id"));

        // Ours is the stable one: it is minted by AuthenticationService and is not subject
        // to the handler's remapping rules.
        Assert.Equal("our-id", principal.GetUserId());
    }

    [Fact]
    public void GetUserId_ReturnsNull_WithNeitherClaim()
    {
        var principal = APrincipalWith(new Claim(ClaimTypes.Email, "nick@example.com"));

        Assert.Null(principal.GetUserId());
    }

    [Fact]
    public void GetUserId_ReturnsNull_ForAnAnonymousPrincipal()
    {
        Assert.Null(new ClaimsPrincipal().GetUserId());
    }

    [Fact]
    public void GetUserId_Throws_WithNoPrincipal()
    {
        Assert.Throws<ArgumentNullException>(() => ((ClaimsPrincipal)null!).GetUserId());
    }

    private static ClaimsPrincipal APrincipalWith(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "TestAuth"));
}
