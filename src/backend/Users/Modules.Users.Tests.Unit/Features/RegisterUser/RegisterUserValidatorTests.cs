using Modules.Users.Features.Features.LoginUser;
using Modules.Users.Features.Features.RefreshToken;
using Modules.Users.Features.Features.RegisterUser;
using Modules.Users.Features.Features.UpdateUser;
using Modules.Users.Features.Features.UpdateUserRole;

namespace Modules.Users.Tests.Unit.Features.RegisterUser;

/// <summary>
/// Covers <c>RegisterUserRequestValidator</c>.
/// </summary>
public class RegisterUserValidatorTests
{
    private readonly RegisterUserRequestValidator _registerValidator = new();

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
}
