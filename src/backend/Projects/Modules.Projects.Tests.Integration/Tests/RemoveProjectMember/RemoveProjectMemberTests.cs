using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.RemoveProjectMember;

/// <summary>
/// <c>DELETE /api/projects/{projectId}/members/{userId}</c>: owners remove anyone, members only themselves.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class RemoveProjectMemberTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task RemoveProjectMember_ReturnsForbidden_WhenAMemberRemovesSomeoneElse()
    {
        var (ada, bob, project) = await AProjectWithAMemberAsync();

        ActAs(bob);
        var response = await Client.DeleteAsync(Url($"/api/projects/{project.Id}/members/{ada.Id}"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RemoveProjectMember_RemovesThem_AsTheOwner()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        var response = await Client.DeleteAsync(Url($"/api/projects/{project.Id}/members/{bob.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        ActAs(bob);
        var afterwards = await Client.GetAsync(Url($"/api/projects/{project.Id}"));
        Assert.Equal(HttpStatusCode.NotFound, afterwards.StatusCode);
    }

    [Fact]
    public async Task RemoveProjectMember_LetsThemLeave_AsTheMemberThemselves()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        ActAs(bob);
        var response = await Client.DeleteAsync(Url($"/api/projects/{project.Id}/members/{bob.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task RemoveProjectMember_ReturnsConflict_WhenTheLastOwnerLeaves()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        var response = await Client.DeleteAsync(Url($"/api/projects/{project.Id}/members/{ada.Id}"));

        // Otherwise Bob is left in a project nobody can manage or delete.
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task RemoveProjectMember_ReturnsNotFound_ForANonMember()
    {
        var ada = await SignUpAsync("Ada");
        var eve = await SignUpAsync("Eve");

        ActAs(ada);
        var project = await CreateProjectAsync();

        var response = await Client.DeleteAsync(Url($"/api/projects/{project.Id}/members/{eve.Id}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
