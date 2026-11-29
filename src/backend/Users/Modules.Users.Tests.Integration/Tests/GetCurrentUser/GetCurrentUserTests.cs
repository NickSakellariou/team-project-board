using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.GetCurrentUser;

/// <summary>
/// <c>GET /api/users/me</c>, over HTTP against a real database.
/// </summary>
public class GetCurrentUserTests(UsersApiFactory factory) : BaseApiTest(factory)
{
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
}
