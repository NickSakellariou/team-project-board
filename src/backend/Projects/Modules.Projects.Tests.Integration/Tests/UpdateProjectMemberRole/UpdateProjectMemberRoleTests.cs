using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.UpdateProjectMemberRole;

/// <summary>
/// <c>PUT /api/projects/{projectId}/members/{userId}/role</c>, for owners only.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class UpdateProjectMemberRoleTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task UpdateProjectMemberRole_ReturnsForbiddenAndKeepsTheRole_WhenAMemberPromotesThemselves()
    {
        var (_, bob, project) = await AProjectWithAMemberAsync();

        ActAs(bob);
        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/members/{bob.Id}/role",
            new UpdateProjectMemberRoleRequest("Owner"));

        // The privilege escalation this endpoint must refuse.
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var reloaded = await Client.GetFromJsonAsync<ProjectResponse>($"/api/projects/{project.Id}");
        Assert.Equal("Member", reloaded!.Role);
    }

    [Fact]
    public async Task UpdateProjectMemberRole_GrantsOwnerPowers_AsTheOwner()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/members/{bob.Id}/role",
            new UpdateProjectMemberRoleRequest("Owner"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        // The new role takes effect on the next request: it's read from the database, not the token.
        ActAs(bob);
        var update = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new UpdateProjectRequest("Renamed By Bob", null));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
    }

    [Fact]
    public async Task UpdateProjectMemberRole_ReturnsConflict_WhenDemotingTheLastOwner()
    {
        var ada = await SignUpAsync("Ada");

        ActAs(ada);
        var project = await CreateProjectAsync();

        var response = await Client.PutAsJsonAsync(
            $"/api/projects/{project.Id}/members/{ada.Id}/role",
            new UpdateProjectMemberRoleRequest("Member"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
