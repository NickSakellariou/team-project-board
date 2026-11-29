using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.UpdateUserRole;

/// <summary>
/// <c>PUT /api/users/{userId}/role</c>, which needs <c>users:update</c>.
/// </summary>
/// <remarks>Includes the guard that an admin can't change their own role.</remarks>
public class UpdateUserRoleTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task UpdateUserRole_IsRejected_WhenChangingYourOwnRole()
    {
        var admin = await AuthenticateAsAdminAndGetSelfAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{admin.Id}/role",
            new UpdateUserRoleRequest("User"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUserRole_LeavesTheRoleIntact_WhenChangingYourOwnRole()
    {
        var admin = await AuthenticateAsAdminAndGetSelfAsync();

        await Client.PutAsJsonAsync($"/api/users/{admin.Id}/role", new UpdateUserRoleRequest("User"));

        var current = await Client.GetFromJsonAsync<UserResponse>("/api/users/me");

        Assert.NotNull(current);
        Assert.Equal(["Admin"], current.Roles);
    }

    [Fact]
    public async Task UpdateUserRole_IsStillAllowed_WhenChangingSomeoneElsesRole()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{target.Id}/role",
            new UpdateUserRoleRequest("Admin"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUserRole_ChangesTheRole_AsAnAdmin()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{target.Id}/role",
            new UpdateUserRoleRequest("Admin"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<UserResponse>();

        Assert.NotNull(updated);
        // Exactly one role: the old one is removed rather than added to.
        Assert.Equal(["Admin"], updated.Roles);
    }

    [Fact]
    public async Task UpdateUserRole_ReturnsForbidden_AsAnOrdinaryUser()
    {
        var target = await RegisterAsync("target@example.com", displayName: "Target");
        await RegisterAsync();

        var tokens = await LoginAsync();
        Authenticate(tokens.AccessToken);

        // The privilege-escalation attempt this endpoint exists to refuse.
        var response = await Client.PutAsJsonAsync(
            $"/api/users/{target.Id}/role",
            new UpdateUserRoleRequest("Admin"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateUserRole_ReturnsBadRequest_WithAnUnknownRole()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/users/{target.Id}/role",
            new UpdateUserRoleRequest("Superuser"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
