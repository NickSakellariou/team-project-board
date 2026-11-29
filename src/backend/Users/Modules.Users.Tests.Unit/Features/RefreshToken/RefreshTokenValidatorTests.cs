using Modules.Users.Features.Features.LoginUser;
using Modules.Users.Features.Features.RefreshToken;
using Modules.Users.Features.Features.RegisterUser;
using Modules.Users.Features.Features.UpdateUser;
using Modules.Users.Features.Features.UpdateUserRole;

namespace Modules.Users.Tests.Unit.Features.RefreshToken;

/// <summary>
/// Covers <c>RefreshTokenRequestValidator</c>.
/// </summary>
public class RefreshTokenValidatorTests
{
    private readonly RefreshTokenRequestValidator _refreshValidator = new();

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
