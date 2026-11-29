using Microsoft.AspNetCore.Identity;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Policies;
using Modules.Users.Features.Features.GetUserById;
using Modules.Users.Tests.Unit.Configuration;
using NSubstitute;

namespace Modules.Users.Tests.Unit.Features.GetUserById;

/// <summary>
/// Covers <see cref="GetUserByIdHandler"/>.
/// </summary>
public class GetUserByIdHandlerTests
{
    private readonly UserManager<User> _userManager = IdentitySubstitutes.UserManager();

    private GetUserByIdHandler CreateHandler() => new(_userManager);

    [Fact]
    public async Task HandleAsync_ReturnsTheirProfileAndRoles_ForAnExistingUser()
    {
        var user = IdentitySubstitutes.AUser("user-2", "Someone Else");
        _userManager.FindByIdAsync("user-2").Returns(user);
        _userManager.GetRolesAsync(user).Returns<IList<string>>([SystemRoles.Admin]);

        var result = await CreateHandler().HandleAsync("user-2", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("user-2", result.Value!.Id);
        Assert.Equal("Someone Else", result.Value.DisplayName);
        Assert.Equal([SystemRoles.Admin], result.Value.Roles);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_ForAnUnknownId()
    {
        _userManager.FindByIdAsync("missing").Returns((User?)null);

        var result = await CreateHandler().HandleAsync("missing", CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Users.NotFound", result.FirstError.Code);
        Assert.Contains("missing", result.FirstError.Description, StringComparison.Ordinal);
    }
}
