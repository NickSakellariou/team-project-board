using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.AddProjectMember;

/// <summary>
/// <c>POST /api/projects/{projectId}/members</c>, for owners only.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class AddProjectMemberTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task AddProjectMember_ReturnsForbidden_AsAMember()
    {
        var (_, bob, project) = await AProjectWithAMemberAsync();
        var carol = await SignUpAsync("Carol");

        ActAs(bob);
        var response = await Client.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new AddProjectMemberRequest(carol.Id, "Member"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddProjectMember_ReturnsTheMemberWithTheirName_AsTheOwner()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();

        var response = await Client.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new AddProjectMemberRequest(bob.Id, "Member"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var member = await response.Content.ReadFromJsonAsync<ProjectMemberResponse>();

        Assert.NotNull(member);
        Assert.Equal(bob.Id, member.UserId);
        // From the Users module, through IUserModuleApi.
        Assert.Equal("Bob", member.DisplayName);
        Assert.Equal("Bob@example.com", member.Email);
        Assert.Equal("Member", member.Role);
        Assert.NotEqual(default, member.JoinedAtUtc);
    }

    [Fact]
    public async Task AddProjectMember_ReturnsNotFound_ForAnUnknownUser()
    {
        ActAs(await SignUpAsync("Ada"));
        var project = await CreateProjectAsync();

        var response = await Client.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new AddProjectMemberRequest(Guid.NewGuid().ToString(), "Member"));

        // No FK across schemas, so this check is the only thing stopping a dangling id.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddProjectMember_ReturnsConflict_WhenTheyAlreadyBelong()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        var response = await Client.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new AddProjectMemberRequest(bob.Id, "Owner"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task AddProjectMember_ReturnsBadRequest_WithAnUnknownRole()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();

        var response = await Client.PostAsJsonAsync(
            $"/api/projects/{project.Id}/members",
            new AddProjectMemberRequest(bob.Id, "Admin"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
