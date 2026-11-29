using Modules.Projects.Domain.Entities;
using Modules.Projects.Features.Features.AddProjectMember;
using Modules.Projects.Features.Features.CreateProject;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Features.Features.UpdateProject;
using Modules.Projects.Features.Features.UpdateProjectMemberRole;

namespace Modules.Projects.Tests.Unit.Features.Shared;

/// <summary>
/// Covers <c>ProjectRoleNames</c>, the role names every request accepts.
/// </summary>
public class ProjectRoleNamesTests
{
    [Fact]
    public void IsKnown_ReturnsFalse_ForNull()
    {
        // A JSON body with no "role" binds null, not "".
        Assert.False(ProjectRoleNames.IsKnown(null));
    }

    [Fact]
    public void UnknownRoleMessage_NamesEveryRole()
    {
        Assert.Equal("Role must be one of: Member, Owner.", ProjectRoleNames.UnknownRoleMessage);
    }
}
