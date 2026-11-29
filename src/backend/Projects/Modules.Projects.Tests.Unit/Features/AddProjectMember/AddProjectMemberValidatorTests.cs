using Modules.Projects.Domain.Entities;
using Modules.Projects.Features.Features.AddProjectMember;
using Modules.Projects.Features.Features.CreateProject;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Features.Features.UpdateProject;
using Modules.Projects.Features.Features.UpdateProjectMemberRole;

namespace Modules.Projects.Tests.Unit.Features.AddProjectMember;

/// <summary>
/// Covers <c>AddProjectMemberRequestValidator</c>.
/// </summary>
public class AddProjectMemberValidatorTests
{
    private readonly AddProjectMemberRequestValidator _addMemberValidator = new();

    [Fact]
    public void AddProjectMember_Passes_WithAUserAndARole()
    {
        Assert.True(_addMemberValidator.Validate(new AddProjectMemberRequest("user-1", "Member")).IsValid);
    }

    [Theory]
    [InlineData("", "Member")]
    [InlineData("user-1", "")]
    [InlineData("user-1", "Admin")]
    public void AddProjectMember_Fails_WithAMissingOrUnknownValue(string userId, string role)
    {
        Assert.False(_addMemberValidator.Validate(new AddProjectMemberRequest(userId, role)).IsValid);
    }
}
