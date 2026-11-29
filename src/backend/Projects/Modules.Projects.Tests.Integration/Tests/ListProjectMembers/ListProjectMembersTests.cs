using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.ListProjectMembers;

/// <summary>
/// <c>GET /api/projects/{projectId}/members</c>, for members only.
/// </summary>
/// <remarks>Outsiders get 404 and members 403 for owner-only actions (ADR-0012); each refusal also checks nothing changed.</remarks>
public class ListProjectMembersTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task ListProjectMembers_ReturnsNotFound_ForANonMember()
    {
        ActAs(await SignUpAsync("Ada"));
        var project = await CreateProjectAsync();

        ActAs(await SignUpAsync("Eve"));
        var response = await Client.GetAsync(Url($"/api/projects/{project.Id}/members"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ListProjectMembers_ReturnsOwnersFirstThenByName_ForAMember()
    {
        var ada = await SignUpAsync("Ada");
        var zoe = await SignUpAsync("Zoe");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, zoe.Id);
        await AddMemberAsync(project.Id, bob.Id);

        ActAs(bob);
        var members = await Client.GetFromJsonAsync<List<ProjectMemberResponse>>(
            $"/api/projects/{project.Id}/members");

        Assert.NotNull(members);
        Assert.Equal(["Ada", "Bob", "Zoe"], members.Select(member => member.DisplayName));
        Assert.Equal(["Owner", "Member", "Member"], members.Select(member => member.Role));
    }
}
