using System.Net.Http.Headers;
using System.Net.Http.Json;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Configuration;

/// <summary>
/// Shared setup for tests that call the API over HTTP.
/// </summary>
/// <remarks>Most tests need two or three people, so helpers sign users up and switch between them.</remarks>
[Collection(ApiCollection.Name)]
public abstract class BaseApiTest(ProjectsApiFactory factory) : IAsyncLifetime
{
    /// <summary>An HttpClient wired into the in-memory application.</summary>
    protected HttpClient Client { get; private set; } = null!;

    /// <summary>The running application, for the few tests that look behind the API.</summary>
    protected ProjectsApiFactory Factory { get; } = factory;

    public Task InitializeAsync()
    {
        Client = Factory.CreateClient();
        return Task.CompletedTask;
    }

    // Runs after every test, so each one starts against empty tables.
    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.ResetDatabaseAsync();
    }

    /// <summary>Registers <c>{name}@example.com</c> and signs them in, without switching to them.</summary>
    protected async Task<SignedInUser> SignUpAsync(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var email = $"{name}@example.com";

        var register = await Client.PostAsJsonAsync(
            "/api/users/register",
            new RegisterUserRequest(email, TestUsers.Password, name));
        register.EnsureSuccessStatusCode();
        var user = (await register.Content.ReadFromJsonAsync<UserResponse>())!;

        return new SignedInUser(user.Id, await LoginAsync(email, TestUsers.Password));
    }

    /// <summary>Signs in as the seeded admin, without switching to them.</summary>
    protected async Task<SignedInUser> SignInAsAdminAsync()
    {
        var token = await LoginAsync(TestUsers.AdminEmail, TestUsers.AdminPassword);

        var me = await SendAsAsync(token, HttpMethod.Get, "/api/users/me");
        var user = (await me.Content.ReadFromJsonAsync<UserResponse>())!;

        return new SignedInUser(user.Id, token);
    }

    /// <summary>Makes every later request on <see cref="Client"/> come from <paramref name="user"/>.</summary>
    protected void ActAs(SignedInUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.AccessToken);
    }

    /// <summary>Creates a project as the current user and returns it.</summary>
    protected async Task<ProjectResponse> CreateProjectAsync(string name = "Apollo", string? description = null)
    {
        var response = await Client.PostAsJsonAsync("/api/projects", new CreateProjectRequest(name, description));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ProjectResponse>())!;
    }

    /// <summary>Adds a member as the current user, who must own the project.</summary>
    protected async Task AddMemberAsync(Guid projectId, string userId, string role = "Member")
    {
        var response = await Client.PostAsJsonAsync(
            $"/api/projects/{projectId}/members",
            new AddProjectMemberRequest(userId, role));

        response.EnsureSuccessStatusCode();
    }

    /// <summary>Signs up Ada, who owns "Apollo", and Bob, a plain member of it. Leaves Ada acting.</summary>
    protected async Task<(SignedInUser Ada, SignedInUser Bob, ProjectResponse Project)> AProjectWithAMemberAsync()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync("Apollo");
        await AddMemberAsync(project.Id, bob.Id);

        return (ada, bob, project);
    }

    /// <summary>Shorthand for a relative URI.</summary>
    protected static Uri Url(string path) => new(path, UriKind.Relative);

    private async Task<string> LoginAsync(string email, string password)
    {
        var response = await Client.PostAsJsonAsync("/api/users/login", new LoginUserRequest(email, password));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TokenResponse>())!.AccessToken;
    }

    private async Task<HttpResponseMessage> SendAsAsync(string token, HttpMethod method, string path)
    {
        using var request = new HttpRequestMessage(method, Url(path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return response;
    }
}
