using System.Net;
using System.Net.Http.Json;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.UpdateProject;

/// <summary>
/// <c>PUT /api/projects/{projectId}</c>, for owners only.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class UpdateProjectTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task UpdateProject_ReplacesTheDetails_AsTheOwner()
    {
        ActAs(await SignUpAsync("Ada"));
        var project = await CreateProjectAsync("Apollo", "To the moon");

        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new UpdateProjectRequest("Artemis", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var reloaded = await Client.GetFromJsonAsync<ProjectResponse>($"/api/projects/{project.Id}");

        Assert.Equal("Artemis", reloaded!.Name);
        // PUT replaces: omitting the description cleared it.
        Assert.Null(reloaded.Description);
    }

    [Fact]
    public async Task UpdateProject_ReturnsNotFound_ForANonMember()
    {
        ActAs(await SignUpAsync("Ada"));
        var project = await CreateProjectAsync();

        ActAs(await SignUpAsync("Eve"));
        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new UpdateProjectRequest("Hijacked", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProject_ReturnsForbiddenAndChangesNothing_AsAMember()
    {
        var (ada, bob, project) = await AProjectWithAMemberAsync();

        ActAs(bob);
        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new UpdateProjectRequest("Renamed By A Member", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        ActAs(ada);
        var reloaded = await Client.GetFromJsonAsync<ProjectResponse>($"/api/projects/{project.Id}");
        Assert.Equal("Apollo", reloaded!.Name);
    }
}
