using System.Net;
using System.Net.Http.Json;
using Modules.Users.Tests.Integration.Configuration;
using Modules.Users.Tests.Integration.Contracts.Requests;
using Modules.Users.Tests.Integration.Contracts.Responses;

namespace Modules.Users.Tests.Integration.Tests.RegisterUser;

/// <summary>
/// <c>POST /api/users/register</c>, over HTTP against a real database.
/// </summary>
public class RegisterUserTests(UsersApiFactory factory) : BaseApiTest(factory)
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
}
