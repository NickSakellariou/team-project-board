using System.Diagnostics;
using Modules.Users.Features.Tracing;
using Modules.Users.PublicApi;
using Modules.Users.PublicApi.Contracts;

namespace Modules.Users.Features.InternalApi.Decorators;

/// <summary>
/// Wraps <see cref="IUserModuleApi"/> in a span, so a trace shows when another module calls Users.
/// </summary>
/// <remarks>A decorator, so <see cref="UserModuleApi"/> stays free of tracing code.</remarks>
internal sealed class TracedUserModuleApi(UserModuleApi inner) : IUserModuleApi
{
    /// <inheritdoc />
    public async Task<bool> UserExistsAsync(string userId, CancellationToken cancellationToken)
    {
        using var activity = StartActivity("UserExists");

        try
        {
            return await inner.UserExistsAsync(userId, cancellationToken);
        }
        catch (Exception exception)
        {
            activity?.AddException(exception);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(
        IReadOnlyCollection<string> userIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        using var activity = StartActivity("GetUsers");
        activity?.SetTag("users.requested", userIds.Count);

        try
        {
            var users = await inner.GetUsersAsync(userIds, cancellationToken);
            activity?.SetTag("users.found", users.Count);

            return users;
        }
        catch (Exception exception)
        {
            activity?.AddException(exception);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }

    // Ids are deliberately not tagged: they're personal data, and the HTTP span already has the caller.
    private static Activity? StartActivity(string operation)
    {
        var activity = UsersActivitySource.Instance.StartActivity($"{UsersActivitySource.Instance.Name}.api {operation}");
        activity?.SetTag("module", UsersActivitySource.Instance.Name);
        activity?.SetTag("operation", operation);

        return activity;
    }
}
