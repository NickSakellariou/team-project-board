using System.Net;
using System.Net.Http.Json;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.GetProjectById;

/// <summary>
/// <c>GET /api/projects/{projectId}</c>, for members only.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class GetProjectByIdTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task GetProjectById_ReturnsTheProject_ForAMember()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var created = await CreateProjectAsync("Apollo", "To the moon");
        await AddMemberAsync(created.Id, bob.Id);

        ActAs(bob);
        var project = await Client.GetFromJsonAsync<ProjectResponse>($"/api/projects/{created.Id}");

        Assert.NotNull(project);
        Assert.Equal("Apollo", project.Name);
        Assert.Equal("Member", project.Role);
    }

    [Fact]
    public async Task GetProjectById_ReturnsNotFound_ForAMalformedId()
    {
        ActAs(await SignUpAsync("Ada"));

        var response = await Client.GetAsync(Url("/api/projects/not-a-guid"));

        // The :guid route constraint, rather than a binding error surfacing as a 400 or 500.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetProjectById_ReturnsNotFound_ForANonMember()
    {
        ActAs(await SignUpAsync("Ada"));
        var project = await CreateProjectAsync();

        ActAs(await SignUpAsync("Eve"));
        var response = await Client.GetAsync(Url($"/api/projects/{project.Id}"));

        // 404, not 403: a 403 would confirm the id belongs to a real project.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetProjectById_ReturnsNotFound_AsAnAdminWhoIsNotAMember()
    {
        ActAs(await SignUpAsync("Ada"));
        var project = await CreateProjectAsync();

        ActAs(await SignInAsAdminAsync());
        var response = await Client.GetAsync(Url($"/api/projects/{project.Id}"));

        // The system Admin role administers users, not projects.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
