using Modules.Users.Features.Features.LoginUser;
using Modules.Users.Features.Features.RefreshToken;
using Modules.Users.Features.Features.RegisterUser;
using Modules.Users.Features.Features.UpdateUser;
using Modules.Users.Features.Features.UpdateUserRole;

namespace Modules.Users.Tests.Unit.Features.UpdateUserRole;

/// <summary>
/// Covers <c>UpdateUserRoleRequestValidator</c>.
/// </summary>
public class UpdateUserRoleValidatorTests
{
    private readonly UpdateUserRoleRequestValidator _roleValidator = new();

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
}
