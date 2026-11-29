using Modules.Users.Features.Users.LoginUser;
using Modules.Users.Features.Users.RefreshToken;
using Modules.Users.Features.Users.RegisterUser;
using Modules.Users.Features.Users.UpdateUser;
using Modules.Users.Features.Users.UpdateUserRole;

namespace Modules.Users.Tests.Unit.Users;

/// <summary>
/// Covers the FluentValidation rules.
/// </summary>
public class ValidatorTests
{
    private readonly RegisterUserRequestValidator _registerValidator = new();
    private readonly LoginUserRequestValidator _loginValidator = new();
    private readonly UpdateUserRoleRequestValidator _roleValidator = new();
    private readonly UpdateUserRequestValidator _updateValidator = new();
    private readonly RefreshTokenRequestValidator _refreshValidator = new();

    [Fact]
    public void RegisterUser_Passes_WithValidRequest()
    {
        var result = _registerValidator.Validate(
            new RegisterUserRequest("nick@example.com", "Password1", "Nick"));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Password1", "Nick")]
    [InlineData("not-an-email", "Password1", "Nick")]
    [InlineData("nick@example.com", "short", "Nick")]
    [InlineData("nick@example.com", "", "Nick")]
    [InlineData("nick@example.com", "Password1", "")]
    public void RegisterUser_Fails_WithInvalidRequest(string email, string password, string displayName)
    {
        var result = _registerValidator.Validate(new RegisterUserRequest(email, password, displayName));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void RegisterUser_Fails_WithAnExcessivelyLongPassword()
    {
        // Hashing is slow, so an unbounded password is a cheap DoS.
        var request = new RegisterUserRequest("nick@example.com", new string('a', 200), "Nick");

        Assert.False(_registerValidator.Validate(request).IsValid);
    }

    [Fact]
    public void LoginUser_DoesNotEnforceThePasswordPolicy()
    {
        // Would lock out passwords set under an older policy.
        var result = _loginValidator.Validate(new LoginUserRequest("nick@example.com", "short"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void LoginUser_Fails_WithMissingPassword()
    {
        Assert.False(_loginValidator.Validate(new LoginUserRequest("nick@example.com", "")).IsValid);
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("User", true)]
    [InlineData("Superuser", false)]
    [InlineData("admin", false)]
    [InlineData("", false)]
    public void UpdateUserRole_AcceptsOnlyKnownRoles(string role, bool expectedValid)
    {
        // Role names are case-sensitive.
        var result = _roleValidator.Validate(new UpdateUserRoleRequest(role));

        Assert.Equal(expectedValid, result.IsValid);
    }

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

    [Fact]
    public void RefreshToken_Passes_WithBothTokens()
    {
        Assert.True(_refreshValidator.Validate(new RefreshTokenRequest("access", "refresh")).IsValid);
    }

    [Theory]
    [InlineData("", "refresh")]
    [InlineData("access", "")]
    [InlineData("", "")]
    public void RefreshToken_Fails_WithAMissingToken(string accessToken, string refreshToken)
    {
        // Both halves are required.
        var result = _refreshValidator.Validate(new RefreshTokenRequest(accessToken, refreshToken));

        Assert.False(result.IsValid);
    }
}
