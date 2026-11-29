using Modules.Users.Features.Features.LoginUser;
using Modules.Users.Features.Features.RefreshToken;
using Modules.Users.Features.Features.RegisterUser;
using Modules.Users.Features.Features.UpdateUser;
using Modules.Users.Features.Features.UpdateUserRole;

namespace Modules.Users.Tests.Unit.Features.UpdateUser;

/// <summary>
/// Covers <c>UpdateUserRequestValidator</c>.
/// </summary>
public class UpdateUserValidatorTests
{
    private readonly UpdateUserRequestValidator _updateValidator = new();

    [Fact]
    public void UpdateUser_Passes_WithAValidDisplayName()
    {
        Assert.True(_updateValidator.Validate(new UpdateUserRequest("Nick")).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateUser_Fails_WithABlankDisplayName(string displayName)
    {
        // Whitespace-only would render as an empty label.
        Assert.False(_updateValidator.Validate(new UpdateUserRequest(displayName)).IsValid);
    }

    [Fact]
    public void UpdateUser_Passes_AtTheLengthLimit()
    {
        // Both sides of the boundary.
        Assert.True(_updateValidator.Validate(new UpdateUserRequest(new string('a', 128))).IsValid);
    }

    [Fact]
    public void UpdateUser_Fails_PastTheLengthLimit()
    {
        Assert.False(_updateValidator.Validate(new UpdateUserRequest(new string('a', 129))).IsValid);
    }
}
