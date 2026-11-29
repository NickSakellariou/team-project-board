using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.RefreshToken;

/// <summary>
/// <c>POST /api/users/refresh</c>: rotation and replay detection. Forged tokens are in <c>TokenSecurityTests</c>.
/// </summary>
public class RefreshTokenTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task Refresh_ReturnsNewTokens_WithAValidPair()
    {
        await RegisterAsync();
        var tokens = await LoginAsync();

        var response = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var refreshed = await response.Content.ReadFromJsonAsync<TokenResponse>();

        Assert.NotNull(refreshed);
        // Rotation: a new refresh token every time.
        Assert.NotEqual(tokens.RefreshToken, refreshed.RefreshToken);
    }

    [Fact]
    public async Task Refresh_IsRejected_WhenReusingASpentRefreshToken()
    {
        await RegisterAsync();
        var tokens = await LoginAsync();

        var first = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        first.EnsureSuccessStatusCode();

        // The replay: this token was spent by the first refresh.
        var replay = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
    }

    [Fact]
    public async Task Refresh_InvalidatesTheWholeChain_AfterAReplay()
    {
        await RegisterAsync();
        var tokens = await LoginAsync();

        var refreshed = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        var newTokens = (await refreshed.Content.ReadFromJsonAsync<TokenResponse>())!;

        // Trigger the replay detection with the old token...
        await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(tokens.AccessToken, tokens.RefreshToken));

        // ...which kills the legitimate token too, by design.
        var afterReplay = await Client.PostAsJsonAsync(
            "/api/users/refresh",
            new RefreshTokenRequest(newTokens.AccessToken, newTokens.RefreshToken));

        Assert.Equal(HttpStatusCode.BadRequest, afterReplay.StatusCode);
    }
}
