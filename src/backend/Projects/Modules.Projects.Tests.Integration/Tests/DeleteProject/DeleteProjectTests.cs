using System.Net;
using System.Net.Http.Json;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.DeleteProject;

/// <summary>
/// <c>DELETE /api/projects/{projectId}</c>, for owners only.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class DeleteProjectTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task DeleteProject_RemovesItForEveryMember_AsTheOwner()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        var deleteResponse = await Client.DeleteAsync(Url($"/api/projects/{project.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Bob's membership went with it: the cascade, not a leftover row.
        ActAs(bob);
        var projects = await Client.GetFromJsonAsync<List<ProjectResponse>>("/api/projects");
        Assert.Empty(projects!);
    }

    [Fact]
    public async Task DeleteProject_ReturnsForbiddenAndKeepsTheProject_AsAMember()
    {
        var (_, bob, project) = await AProjectWithAMemberAsync();

        ActAs(bob);
        var response = await Client.DeleteAsync(Url($"/api/projects/{project.Id}"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        // A 403 that still deleted would be authorization in name only.
        var stillThere = await Client.GetAsync(Url($"/api/projects/{project.Id}"));
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }
}
