using System.Net;
using System.Net.Http.Json;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.CreateProject;

/// <summary>
/// <c>POST /api/projects</c>, over HTTP against a real database.
/// </summary>
public class CreateProjectTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task CreateProject_ReturnsCreatedWithTheCallerAsOwner()
    {
        ActAs(await SignUpAsync("Ada"));

        var response = await Client.PostAsJsonAsync(
            "/api/projects",
            new CreateProjectRequest("Apollo", "To the moon"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();

        Assert.NotNull(project);
        Assert.Equal("Apollo", project.Name);
        Assert.Equal("To the moon", project.Description);
        Assert.Equal("Owner", project.Role);
        Assert.Equal($"/api/projects/{project.Id}", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task CreateProject_ReturnsUnauthorized_WithoutAToken()
    {
        var response = await Client.PostAsJsonAsync("/api/projects", new CreateProjectRequest("Apollo", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateProject_ReturnsBadRequest_WithABlankName()
    {
        ActAs(await SignUpAsync("Ada"));

        var response = await Client.PostAsJsonAsync("/api/projects", new CreateProjectRequest("", null));

        // Proves the validator is wired into the endpoint, not merely written.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateProject_StampsTheCreationTime()
    {
        ActAs(await SignUpAsync("Ada"));

        var project = await CreateProjectAsync();

        // Set by AuditableInterceptor, so a default value means it never ran for this context.
        Assert.InRange(project.CreatedAtUtc, DateTime.UtcNow.AddMinutes(-5), DateTime.UtcNow.AddMinutes(1));
    }
}
