using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Modules.Common.Domain.Events;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Entities;
using Modules.Users.Features.Features.DeleteUser;
using Modules.Users.PublicApi.Events;
using Modules.Users.Tests.Unit.Configuration;
using NSubstitute;

namespace Modules.Users.Tests.Unit.Features.DeleteUser;

/// <summary>
/// Covers <see cref="DeleteUserHandler"/>.
/// </summary>
public class DeleteUserHandlerTests
{
    private const string CallerId = "admin-1";

    private readonly UserManager<User> _userManager = IdentitySubstitutes.UserManager();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private DeleteUserHandler CreateHandler() =>
        new(_userManager, _eventPublisher, NullLogger<DeleteUserHandler>.Instance);

    [Fact]
    public async Task HandleAsync_PublishesUserDeleted_WithAnotherUser()
    {
        var user = IdentitySubstitutes.AUser("user-2");
        _userManager.FindByIdAsync("user-2").Returns(user);
        _userManager.DeleteAsync(user).Returns(IdentityResult.Success);

        await CreateHandler().HandleAsync("user-2", CallerId, CancellationToken.None);

        // Other modules (Projects) clean up their references to the user from this event.
        await _eventPublisher.Received(1).PublishAsync(new UserDeletedEvent("user-2"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_PublishesNothing_WhenIdentityRefusesTheDelete()
    {
        var user = IdentitySubstitutes.AUser("user-2");
        _userManager.FindByIdAsync("user-2").Returns(user);
        _userManager.DeleteAsync(user).Returns(IdentitySubstitutes.Failed("ConcurrencyFailure", "Stale record."));

        await CreateHandler().HandleAsync("user-2", CallerId, CancellationToken.None);

        // Otherwise Projects would strip the memberships of an account that still exists.
        await _eventPublisher.DidNotReceiveWithAnyArgs().PublishAsync(default(UserDeletedEvent)!, default);
    }

    [Fact]
    public async Task HandleAsync_PublishesNothing_WhenTheCallerIsTheTarget()
    {
        await CreateHandler().HandleAsync(CallerId, CallerId, CancellationToken.None);

        await _eventPublisher.DidNotReceiveWithAnyArgs().PublishAsync(default(UserDeletedEvent)!, default);
    }

    [Fact]
    public async Task HandleAsync_DeletesThem_WithAnotherUser()
    {
        var user = IdentitySubstitutes.AUser("user-2");
        _userManager.FindByIdAsync("user-2").Returns(user);
        _userManager.DeleteAsync(user).Returns(IdentityResult.Success);

        var result = await CreateHandler().HandleAsync("user-2", CallerId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        await _userManager.Received(1).DeleteAsync(user);
    }

    [Fact]
    public async Task HandleAsync_ReturnsCannotDeleteSelf_WhenTheCallerIsTheTarget()
    {
        var result = await CreateHandler().HandleAsync(CallerId, CallerId, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Users.CannotDeleteSelf", result.FirstError.Code);
        Assert.Equal(ErrorType.Conflict, result.FirstError.Type);
    }

    [Fact]
    public async Task HandleAsync_DoesNotTouchTheDatabase_WhenTheCallerIsTheTarget()
    {
        await CreateHandler().HandleAsync(CallerId, CallerId, CancellationToken.None);

        // The guard must run before the lookup.
        await _userManager.DidNotReceive().FindByIdAsync(Arg.Any<string>());
        await _userManager.DidNotReceive().DeleteAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenTheUserDoesNotExist()
    {
        _userManager.FindByIdAsync("missing").Returns((User?)null);

        var result = await CreateHandler().HandleAsync("missing", CallerId, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Users.NotFound", result.FirstError.Code);
        Assert.Equal(ErrorType.NotFound, result.FirstError.Type);
        await _userManager.DidNotReceive().DeleteAsync(Arg.Any<User>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsDeleteFailed_WhenIdentityRefusesTheDelete()
    {
        var user = IdentitySubstitutes.AUser("user-2");
        _userManager.FindByIdAsync("user-2").Returns(user);
        _userManager.DeleteAsync(user).Returns(IdentitySubstitutes.Failed("ConcurrencyFailure", "Stale record."));

        var result = await CreateHandler().HandleAsync("user-2", CallerId, CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Users.DeleteFailed", result.FirstError.Code);
        // Identity's own description is preserved rather than replaced with our wording.
        Assert.Contains("Stale record.", result.FirstError.Description, StringComparison.Ordinal);
    }
}
