using Modules.Users.Features.Features.LoginUser;
using Modules.Users.Features.Features.RefreshToken;
using Modules.Users.Features.Features.RegisterUser;
using Modules.Users.Features.Features.UpdateUser;
using Modules.Users.Features.Features.UpdateUserRole;

namespace Modules.Users.Tests.Unit.Features.LoginUser;

/// <summary>
/// Covers <c>LoginUserRequestValidator</c>.
/// </summary>
public class LoginUserValidatorTests
{
    private readonly LoginUserRequestValidator _loginValidator = new();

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
}
