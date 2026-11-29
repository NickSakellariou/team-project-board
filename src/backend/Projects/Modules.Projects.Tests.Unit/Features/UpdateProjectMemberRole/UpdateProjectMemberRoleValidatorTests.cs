using Modules.Projects.Domain.Entities;
using Modules.Projects.Features.Features.AddProjectMember;
using Modules.Projects.Features.Features.CreateProject;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Features.Features.UpdateProject;
using Modules.Projects.Features.Features.UpdateProjectMemberRole;

namespace Modules.Projects.Tests.Unit.Features.UpdateProjectMemberRole;

/// <summary>
/// Covers <c>UpdateProjectMemberRoleRequestValidator</c>.
/// </summary>
public class UpdateProjectMemberRoleValidatorTests
{
    private readonly UpdateProjectMemberRoleRequestValidator _roleValidator = new();

    [Theory]
    [InlineData("Owner", true)]
    [InlineData("Member", true)]
    [InlineData("owner", false)]
    [InlineData("1", false)]
    [InlineData("", false)]
    public void UpdateProjectMemberRole_AcceptsOnlyExactRoleNames(string role, bool expectedValid)
    {
        // "1" would pass Enum.TryParse and silently mean Owner.
        Assert.Equal(expectedValid, _roleValidator.Validate(new UpdateProjectMemberRoleRequest(role)).IsValid);
    }
}
