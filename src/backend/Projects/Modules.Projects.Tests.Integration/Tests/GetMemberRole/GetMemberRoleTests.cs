using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;
using Modules.Projects.Tests.Integration.Configuration;
using Modules.Projects.Tests.Integration.Contracts.Requests;
using Modules.Projects.Tests.Integration.Contracts.Responses;

namespace Modules.Projects.Tests.Integration.Tests.GetMemberRole;

/// <summary>
/// <c>IProjectModuleApi.GetMemberRoleAsync</c>, the question Boards will ask.
/// </summary>
/// <remarks>Calls the module API directly from DI: it has no endpoint.</remarks>
public class GetMemberRoleTests(ProjectsApiFactory factory) : BaseApiTest(factory)
{
    [Fact]
    public async Task GetMemberRoleAsync_ReturnsTheirRole_ForAMember()
    {
        var ada = await SignUpAsync("Ada");
        var bob = await SignUpAsync("Bob");

        ActAs(ada);
        var project = await CreateProjectAsync();
        await AddMemberAsync(project.Id, bob.Id);

        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IProjectModuleApi>();

        Assert.Equal(ProjectMemberRole.Owner, await api.GetMemberRoleAsync(project.Id, ada.Id, CancellationToken.None));
        Assert.Equal(ProjectMemberRole.Member, await api.GetMemberRoleAsync(project.Id, bob.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetMemberRoleAsync_ReturnsNull_ForANonMemberOrUnknownProject()
    {
        var ada = await SignUpAsync("Ada");
        var eve = await SignUpAsync("Eve");

        ActAs(ada);
        var project = await CreateProjectAsync();

        using var scope = Factory.Services.CreateScope();
        var api = scope.ServiceProvider.GetRequiredService<IProjectModuleApi>();

        // Null, not Member: the nullable projection is what keeps "no row" from reading as the first enum value.
        Assert.Null(await api.GetMemberRoleAsync(project.Id, eve.Id, CancellationToken.None));
        Assert.Null(await api.GetMemberRoleAsync(Guid.NewGuid(), ada.Id, CancellationToken.None));
    }
}
