using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.GetUserById;

/// <summary>
/// <c>GET /api/users/{userId}</c>, which needs <c>users:read</c>.
/// </summary>
/// <remarks>The 403s are the point: a policy can look applied yet never be registered.</remarks>
public class GetUserByIdTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task GetUserById_ReturnsForbidden_AsAnOrdinaryUser()
    {
        var other = await RegisterAsync("other@example.com", displayName: "Other");
        await RegisterAsync();

        var tokens = await LoginAsync();
        Authenticate(tokens.AccessToken);

        var response = await Client.GetAsync(new Uri($"/api/users/{other.Id}", UriKind.Relative));

        // 403, not 401: the caller is authenticated, just not permitted. Getting this
        // distinction wrong sends a signed-in user to a login screen they do not need.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetUserById_ReturnsTheUser_AsAnAdmin()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var user = await Client.GetFromJsonAsync<UserResponse>($"/api/users/{target.Id}");

        Assert.NotNull(user);
        Assert.Equal(target.Id, user.Id);
    }

    [Fact]
    public async Task GetUserById_ReturnsNotFound_ForAnUnknownId()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.GetAsync(
            new Uri($"/api/users/{Guid.NewGuid()}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
