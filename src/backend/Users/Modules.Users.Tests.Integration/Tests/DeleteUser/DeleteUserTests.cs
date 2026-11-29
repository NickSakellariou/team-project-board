using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.DeleteUser;

/// <summary>
/// <c>DELETE /api/users/{userId}</c>, which needs <c>users:delete</c>.
/// </summary>
/// <remarks>Includes the guard that an admin can't delete their own account.</remarks>
public class DeleteUserTests(UsersApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task DeleteUser_IsRejected_WhenDeletingYourOwnAccount()
    {
        var admin = await AuthenticateAsAdminAndGetSelfAsync();

        var response = await Client.DeleteAsync(new Uri($"/api/users/{admin.Id}", UriKind.Relative));

        // 409, not 403: the caller holds users:delete and the request is well formed. What
        // is wrong is the state it would leave behind.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_LeavesTheAccountIntact_WhenDeletingYourOwnAccount()
    {
        var admin = await AuthenticateAsAdminAndGetSelfAsync();

        await Client.DeleteAsync(new Uri($"/api/users/{admin.Id}", UriKind.Relative));

        // The rejection has to mean nothing happened. A guard that returns an error after
        // the delete has already gone through would look identical from the status code.
        var stillThere = await Client.GetAsync(new Uri($"/api/users/{admin.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_IsStillAllowed_WhenDeletingSomeoneElse()
    {
        // The counterweight. A guard that rejected every delete would pass all of the
        // tests above and break the feature.
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var response = await Client.DeleteAsync(new Uri($"/api/users/{target.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_RemovesTheUser_AsAnAdmin()
    {
        var target = await RegisterAsync();
        await AuthenticateAsAdminAsync();

        var deleteResponse = await Client.DeleteAsync(
            new Uri($"/api/users/{target.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await Client.GetAsync(new Uri($"/api/users/{target.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_ReturnsForbidden_AsAnOrdinaryUser()
    {
        var other = await RegisterAsync("other@example.com", displayName: "Other");
        await RegisterAsync();

        var tokens = await LoginAsync();
        Authenticate(tokens.AccessToken);

        var response = await Client.DeleteAsync(new Uri($"/api/users/{other.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_LeavesTheTargetIntact_AsAnOrdinaryUser()
    {
        var other = await RegisterAsync("other@example.com", displayName: "Other");
        await RegisterAsync();

        var tokens = await LoginAsync();
        Authenticate(tokens.AccessToken);

        await Client.DeleteAsync(new Uri($"/api/users/{other.Id}", UriKind.Relative));

        // A 403 that still performed the delete is the failure mode worth ruling out:
        // authorization that runs after the work is authorization in name only.
        await AuthenticateAsAdminAsync();
        var target = await Client.GetAsync(new Uri($"/api/users/{other.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, target.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_ReturnsNotFound_ForAnUnknownId()
    {
        await AuthenticateAsAdminAsync();

        var response = await Client.DeleteAsync(
            new Uri($"/api/users/{Guid.NewGuid()}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
