using Modules.Projects.Domain.Entities;
using Modules.Projects.Features.Features.AddProjectMember;
using Modules.Projects.Features.Features.CreateProject;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Features.Features.UpdateProject;
using Modules.Projects.Features.Features.UpdateProjectMemberRole;

namespace Modules.Projects.Tests.Unit.Features.UpdateProject;

/// <summary>
/// Covers <c>UpdateProjectRequestValidator</c>.
/// </summary>
public class UpdateProjectValidatorTests
{
    private readonly UpdateProjectRequestValidator _updateValidator = new();

    [Fact]
    public void UpdateProject_Fails_WithABlankName()
    {
        Assert.False(_updateValidator.Validate(new UpdateProjectRequest("", "Description")).IsValid);
    }

    [Fact]
    public void UpdateProject_Passes_WithANameAndDescription()
    {
        Assert.True(_updateValidator.Validate(new UpdateProjectRequest("Apollo", "Description")).IsValid);
    }
}
