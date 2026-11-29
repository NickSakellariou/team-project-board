using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.TokenSecurity;

/// <summary>
/// Verifies that a forged access token cannot buy a fresh token pair.
/// </summary>
/// <remarks>
/// Refresh skips the lifetime check, so only the signature protects it. Tested end to end
/// because the claim is that the running app rejects the token.
/// </remarks>
public class TokenSecurityTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task Refresh_IsRejected_WithAnAccessTokenReSignedWithADifferentAlgorithm()
    {
        var tokens = await RegisterAndLoginAsync();

        // Valid HS384 signature with the real key: only AuthenticationService's algorithm pin stops it.
        var forged = ReSign(tokens.AccessToken, UsersApiFactory.SigningKey, SecurityAlgorithms.HmacSha384);

        var response = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(forged, tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_IsRejected_WithAnAccessTokenSignedByADifferentKey()
    {
        var tokens = await RegisterAndLoginAsync();

        var forged = ReSign(
            tokens.AccessToken,
            "an-attackers-own-signing-key-long-enough-for-hmac-sha256",
            SecurityAlgorithms.HmacSha256);

        var response = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(forged, tokens.RefreshToken));

        // The signature is still verified even though the lifetime isn't.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_IsRejected_WithAnUnsignedAccessToken()
    {
        var tokens = await RegisterAndLoginAsync();

        // "alg": "none".
        var original = new JwtSecurityTokenHandler().ReadJwtToken(tokens.AccessToken);
        var unsigned = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: original.Issuer,
            audience: original.Audiences.First(),
            claims: original.Claims,
            notBefore: original.ValidFrom,
            expires: original.ValidTo));

        var response = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(unsigned, tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_DoesNotSpendTheRefreshToken_WithAForgedAccessToken()
    {
        var tokens = await RegisterAndLoginAsync();
        var forged = ReSign(tokens.AccessToken, UsersApiFactory.SigningKey, SecurityAlgorithms.HmacSha384);

        var rejected = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(forged, tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        // Otherwise one forged request could log the real user out.
        var accepted = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoints_ReturnUnauthorized_WithAnAccessTokenSignedByADifferentKey()
    {
        var tokens = await RegisterAndLoginAsync();
        var forged = ReSign(
            tokens.AccessToken,
            "an-attackers-own-signing-key-long-enough-for-hmac-sha256",
            SecurityAlgorithms.HmacSha256);

        Authenticate(forged);

        var response = await Client.GetAsync(new Uri("/api/users/me", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Known gap: the middleware accepts HS384/HS512 (no ValidAlgorithms set). Forging still
    // needs the key, so it's missing defence in depth, not a hole.

    private async Task<TokenResponse> RegisterAndLoginAsync()
    {
        await RegisterAsync();
        return await LoginAsync();
    }

    // Rebuilds the token with the same claims under a new key and algorithm.
    private static string ReSign(string accessToken, string key, string algorithm)
    {
        var original = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);

        var claims = original.Claims
            .Where(claim => !string.Equals(claim.Type, "aud", StringComparison.Ordinal))
            .ToList();

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            algorithm);

        var token = new JwtSecurityToken(
            issuer: original.Issuer,
            audience: original.Audiences.First(),
            claims: claims,
            notBefore: original.ValidFrom,
            expires: original.ValidTo,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
