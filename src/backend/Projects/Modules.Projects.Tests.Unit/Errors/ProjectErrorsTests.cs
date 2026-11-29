using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Errors;

namespace Modules.Projects.Tests.Unit.Errors;

/// <summary>
/// Pins the code, type and message of every error in <see cref="ProjectErrors"/>.
/// </summary>
/// <remarks>Codes are a client contract built from <c>nameof</c>, so a rename would change one silently.</remarks>
public class ProjectErrorsTests
{
    private static readonly Guid ProjectId = Guid.Parse("6f1c2a52-5f0e-4d4b-9a51-3c1d7b0e8f21");

    [Fact]
    public void NotFound_HasTheExpectedCodeAndMessage()
    {
        var error = ProjectErrors.NotFound(ProjectId);

        Assert.Equal("Projects.NotFound", error.Code);
        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Equal($"Project '{ProjectId}' was not found.", error.Description);
    }

    [Fact]
    public void NotOwner_HasTheExpectedCodeAndMessage()
    {
        var error = ProjectErrors.NotOwner();

        Assert.Equal("Projects.NotOwner", error.Code);
        Assert.Equal(ErrorType.Forbidden, error.Type);
        Assert.Equal("Only a project owner can do this.", error.Description);
    }

    [Fact]
    public void UserNotFound_HasTheExpectedCodeAndMessage()
    {
        var error = ProjectErrors.UserNotFound("user-1");

        Assert.Equal("Projects.UserNotFound", error.Code);
        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Equal("User 'user-1' was not found.", error.Description);
    }

    [Fact]
    public void AlreadyMember_HasTheExpectedCodeAndMessage()
    {
        var error = ProjectErrors.AlreadyMember("user-1");

        Assert.Equal("Projects.AlreadyMember", error.Code);
        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Equal("User 'user-1' is already a member of this project.", error.Description);
    }

    [Fact]
    public void MemberNotFound_HasTheExpectedCodeAndMessage()
    {
        var error = ProjectErrors.MemberNotFound("user-1");

        Assert.Equal("Projects.MemberNotFound", error.Code);
        Assert.Equal(ErrorType.NotFound, error.Type);
        Assert.Equal("User 'user-1' is not a member of this project.", error.Description);
    }

    [Fact]
    public void LastOwner_HasTheExpectedCodeAndMessage()
    {
        var error = ProjectErrors.LastOwner();

        Assert.Equal("Projects.LastOwner", error.Code);
        Assert.Equal(ErrorType.Conflict, error.Type);
        Assert.Equal("A project must keep at least one owner.", error.Description);
    }
}
