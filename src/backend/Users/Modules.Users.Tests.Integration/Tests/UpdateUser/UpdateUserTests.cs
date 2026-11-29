using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.UpdateUser;

/// <summary>
/// <c>PUT /api/users/{userId}</c>, which needs <c>users:update</c>.
/// </summary>
public class UpdateUserTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task UpdateUser_ReturnsForbidden_AsAnOrdinaryUser()
    {
        var other = await RegisterAsync("other@example.com", displayName: "Other");
        await RegisterAsync();

        var tokens = await LoginAsync();
        Authenticate(tokens.AccessToken);

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{other.Id}",
            new UpdateUserRequest("Renamed By Someone Else"));

        // So ordinary users can't edit their own profile either, for now (no self-service endpoint).
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUser_ReturnsNotFound_ForAnUnknownId()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{Guid.NewGuid()}",
            new UpdateUserRequest("Renamed"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUser_ReturnsBadRequest_WithABlankDisplayName()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync($"/api/users/{target.Id}", new UpdateUserRequest(""));

        // Proves the validator is actually wired into the endpoint, not merely written.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUser_ChangesTheDisplayName_AsAnAdmin()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{target.Id}",
            new UpdateUserRequest("Renamed"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<UserResponse>();

        Assert.NotNull(updated);
        Assert.Equal("Renamed", updated.DisplayName);
    }
}
