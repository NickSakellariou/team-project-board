using System.Net;
using System.Net.Http.Json;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.ListProjects;

/// <summary>
/// <c>GET /api/projects</c>: only the caller's own projects.
/// </summary>
public class ListProjectsTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task ListProjects_ReturnsOnlyTheCallersProjectsByName()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(bob);
        await CreateProjectAsync("Bob's secret");

        ActAs(ada);
        await CreateProjectAsync("Zephyr");
        await CreateProjectAsync("Apollo");

        var projects = await Client.GetFromJsonAsync<List<ProjectResponse>>("/api/projects");

        Assert.NotNull(projects);
        Assert.Equal(["Apollo", "Zephyr"], projects.Select(project => project.Name));
    }

    [Fact]
    public async Task ListProjects_ReportsTheCallersRoleInEach()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        ActAs(bob);
        var projects = await Client.GetFromJsonAsync<List<ProjectResponse>>("/api/projects");

        var seen = Assert.Single(projects!);
        Assert.Equal(project.Id, seen.Id);
        Assert.Equal("Member", seen.Role);
    }
}
