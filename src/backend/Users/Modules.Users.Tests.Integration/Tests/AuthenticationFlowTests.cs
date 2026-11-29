using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts;

namespace Modules.Users.Tests.Integration.Tests;

/// <summary>
/// Exercises registration, sign-in and token refresh end to end.
/// </summary>
/// <remarks>Catches what unit tests can't: middleware order, unregistered policies, missing claims.</remarks>
public class AuthenticationFlowTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task Register_CreatesTheUser_WithValidRequest()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/users/register",
            new RegisterUserRequest("nick@example.com", "Password1", "Nick"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();

        Assert.NotNull(user);
        Assert.Equal("nick@example.com", user.Email);
        Assert.Equal("Nick", user.DisplayName);
        // Registration never grants Admin, whatever the client sends.
        Assert.Equal(["User"], user.Roles);
    }

    [Fact]
    public async Task Register_ReturnsConflict_WithADuplicateEmail()
    {
        await RegisterAsync();

        var response = await Client.PostAsJsonAsync(
            "/api/users/register",
            new RegisterUserRequest("nick@example.com", "Password1", "Someone Else"));

        // A Conflict error must become a 409, not a 500.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_ReturnsBadRequest_WithAWeakPassword()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/users/register",
            new RegisterUserRequest("nick@example.com", "short", "Nick"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsATokenPair_WithCorrectCredentials()
    {
        await RegisterAsync();

        var tokens = await LoginAsync();

        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
        Assert.True(tokens.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_IsRejected_WithTheWrongPassword()
    {
        await RegisterAsync();

        var response = await Client.PostAsJsonAsync(
            "/api/users/login",
            new LoginUserRequest("nick@example.com", "WrongPassword1"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_IsRejectedTheSameWay_WithAnUnknownEmail()
    {
        // Same as a wrong password, so emails can't be probed.
        var response = await Client.PostAsJsonAsync(
            "/api/users/login",
            new LoginUserRequest("nobody@example.com", "Password1"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsTheCaller_WithAValidToken()
    {
        var registered = await RegisterAsync();
        var tokens = await LoginAsync();
        Authenticate(tokens.AccessToken);

        var user = await Client.GetFromJsonAsync<UserResponse>("/api/users/me");

        Assert.NotNull(user);
        Assert.Equal(registered.Id, user.Id);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUnauthorized_WithoutAToken()
    {
        var response = await Client.GetAsync(new Uri("/api/users/me", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUnauthorized_WithAGarbageToken()
    {
        Authenticate("not-a-real-jwt");

        var response = await Client.GetAsync(new Uri("/api/users/me", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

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
