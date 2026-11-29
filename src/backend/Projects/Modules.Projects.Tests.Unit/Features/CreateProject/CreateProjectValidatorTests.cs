using Modules.Projects.Domain.Entities;
using Modules.Projects.Features.Features.AddProjectMember;
using Modules.Projects.Features.Features.CreateProject;
using Modules.Projects.Features.Features.Shared.Requests;
using Modules.Projects.Features.Features.UpdateProject;
using Modules.Projects.Features.Features.UpdateProjectMemberRole;

namespace Modules.Projects.Tests.Unit.Features.CreateProject;

/// <summary>
/// Covers <c>CreateProjectRequestValidator</c>.
/// </summary>
public class CreateProjectValidatorTests
{
    private readonly CreateProjectRequestValidator _createValidator = new();

    [Fact]
    public void CreateProject_Passes_WithoutADescription()
    {
        Assert.True(_createValidator.Validate(new CreateProjectRequest("Apollo", null)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateProject_Fails_WithABlankName(string name)
    {
        Assert.False(_createValidator.Validate(new CreateProjectRequest(name, null)).IsValid);
    }

    [Fact]
    public void CreateProject_Passes_AtTheNameLengthLimit()
    {
        var request = new CreateProjectRequest(new string('a', Project.NameMaxLength), null);

        Assert.True(_createValidator.Validate(request).IsValid);
    }

    [Fact]
    public void CreateProject_Fails_PastTheNameLengthLimit()
    {
        var request = new CreateProjectRequest(new string('a', Project.NameMaxLength + 1), null);

        Assert.False(_createValidator.Validate(request).IsValid);
    }

    [Fact]
    public void CreateProject_Fails_PastTheDescriptionLengthLimit()
    {
        var request = new CreateProjectRequest("Apollo", new string('a', Project.DescriptionMaxLength + 1));

        Assert.False(_createValidator.Validate(request).IsValid);
    }
}
