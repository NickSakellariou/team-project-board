using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.Infrastructure.Database;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.RemoveDeletedUser;

/// <summary>
/// The <c>UserDeletedEvent</c> handler: deleting an account through the Users module cleans
/// up its memberships here.
/// </summary>
/// <remarks>Drives the real <c>DELETE /api/users/{userId}</c>, so the event crosses modules as in production.</remarks>
public class RemoveDeletedUserTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task DeleteUser_RemovesTheirMembership_ForAMember()
    {
        var (ada, bob, project) = await AProjectWithAMemberAsync();

        await DeleteAccountAsync(bob);

        ActAs(ada);
        var members = await Client.GetFromJsonAsync<List<ProjectMemberResponse>>($"/api/projects/{project.Id}/members");

        var remaining = Assert.Single(members!);
        Assert.Equal(ada.Id, remaining.UserId);
        Assert.Equal(1, await MembershipRowsAsync(project.Id));
    }

    [Fact]
    public async Task DeleteUser_PromotesTheLongestStandingMember_WhenTheLastOwnerIsDeleted()
    {
        var (ada, bob, project) = await AProjectWithAMemberAsync();
        var carol = await SignUpAsync("Carol");
        await AddMemberAsync(project.Id, carol.Id);

        await DeleteAccountAsync(ada);

        // Bob joined before Carol, so he inherits the project; it is never left unmanageable.
        ActAs(bob);
        var asBob = await Client.GetFromJsonAsync<ProjectResponse>($"/api/projects/{project.Id}");
        Assert.Equal("Owner", asBob!.Role);

        ActAs(carol);
        var asCarol = await Client.GetFromJsonAsync<ProjectResponse>($"/api/projects/{project.Id}");
        Assert.Equal("Member", asCarol!.Role);
    }

    [Fact]
    public async Task DeleteUser_DeletesTheProject_WhenItsOnlyMemberIsDeleted()
    {
        var ada = await SignUpAsync("Ada");
        ActAs(ada);
        var project = await CreateProjectAsync();

        await DeleteAccountAsync(ada);

        // Nobody is left who could see it, so the check has to look behind the API.
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProjectsDbContext>();

        Assert.False(await dbContext.Projects.AnyAsync(candidate => candidate.Id == project.Id));
    }

    [Fact]
    public async Task DeleteUser_LeavesOtherProjectsAlone_ForAnUninvolvedUser()
    {
        var (ada, _, project) = await AProjectWithAMemberAsync();
        var eve = await SignUpAsync("Eve");

        await DeleteAccountAsync(eve);

        ActAs(ada);
        var members = await Client.GetFromJsonAsync<List<ProjectMemberResponse>>($"/api/projects/{project.Id}/members");
        Assert.Equal(2, members!.Count);
    }

    private async Task DeleteAccountAsync(SignedInUser user)
    {
        ActAs(await SignInAsAdminAsync());

        var response = await Client.DeleteAsync(Url($"/api/users/{user.Id}"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // Counted in the table, not via the API: the member list hides unknown users anyway.
    private async Task<int> MembershipRowsAsync(Guid projectId)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProjectsDbContext>();

        return await dbContext.ProjectMembers.CountAsync(member => member.ProjectId == projectId);
    }
}
