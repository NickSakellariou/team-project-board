using Microsoft.AspNetCore.Identity;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Entities;
using Modules.Users.Domain.Policies;
using Modules.Users.Features.Features.GetCurrentUser;
using Modules.Users.Tests.Unit.Configuration;
using NSubstitute;

namespace Modules.Users.Tests.Unit.Features.GetCurrentUser;

/// <summary>
/// Covers <see cref="GetCurrentUserHandler"/>.
/// </summary>
public class GetCurrentUserHandlerTests
{
    private readonly UserManager<User> _userManager = IdentitySubstitutes.UserManager();

    private GetCurrentUserHandler CreateHandler() => new(_userManager);

    [Fact]
    public async Task HandleAsync_ReturnsTheirProfileAndRoles_ForAnExistingUser()
    {
        var user = IdentitySubstitutes.AUser("user-1", "Nick");
        _userManager.FindByIdAsync("user-1").Returns(user);
        _userManager.GetRolesAsync(user).Returns<IList<string>>([SystemRoles.User]);

        var result = await CreateHandler().HandleAsync("user-1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("user-1", result.Value!.Id);
        Assert.Equal("Nick", result.Value.DisplayName);
        Assert.Equal([SystemRoles.User], result.Value.Roles);
    }

    [Fact]
    public async Task HandleAsync_ReadsTheStoreRatherThanTrustingTheToken()
    {
        var user = IdentitySubstitutes.AUser("user-1", "Renamed Since The Token Was Issued");
        _userManager.FindByIdAsync("user-1").Returns(user);
        _userManager.GetRolesAsync(user).Returns<IList<string>>([SystemRoles.User]);

        var result = await CreateHandler().HandleAsync("user-1", CancellationToken.None);

        // The access token already carries a display name, up to AccessTokenMinutes stale.
        // Answering from it would show a user their old name after they just changed it.
        Assert.Equal("Renamed Since The Token Was Issued", result.Value!.DisplayName);
        await _userManager.Received(1).FindByIdAsync("user-1");
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenTheAccountHasBeenDeleted()
    {
        _userManager.FindByIdAsync("user-1").Returns((User?)null);

        var result = await CreateHandler().HandleAsync("user-1", CancellationToken.None);

        // Reachable in production: a still-valid token belonging to a since-deleted account.
        Assert.True(result.IsError);
        Assert.Equal("Users.NotFound", result.FirstError.Code);
        Assert.Equal(ErrorType.NotFound, result.FirstError.Type);
    }
}
