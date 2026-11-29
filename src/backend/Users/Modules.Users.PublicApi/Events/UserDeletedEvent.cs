namespace Modules.Users.PublicApi.Events;

/// <summary>
/// Published after a user account is deleted, so modules holding the id can clean up.
/// </summary>
/// <param name="UserId">The deleted user's id. Their account no longer exists.</param>
/// <remarks>
/// In PublicApi so subscribers needn't reference Users internals. In process and not
/// durable: a subscriber that fails leaves its own data behind.
/// </remarks>
public sealed record UserDeletedEvent(string UserId);
