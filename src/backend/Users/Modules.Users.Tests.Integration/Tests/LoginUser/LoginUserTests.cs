using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.LoginUser;

/// <summary>
/// <c>POST /api/users/login</c>, over HTTP against a real database.
/// </summary>
/// <remarks>An unknown email and a wrong password must be indistinguishable.</remarks>
public class LoginUserTests(UsersApiFactory factory) : BaseApiTest(factory)
{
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
}
