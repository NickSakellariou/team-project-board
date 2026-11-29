namespace Modules.Users.PublicApi.Contracts;

/// <summary>
/// The parts of a user that other modules are allowed to see.
/// </summary>
/// <param name="Id">The user's id, used as a foreign key by other modules.</param>
/// <param name="Email">The user's email address.</param>
/// <param name="DisplayName">The name to show in a UI.</param>
/// <remarks>Deliberately minimal: every field here is a promise to other modules.</remarks>
public sealed record UserSummary(string Id, string Email, string DisplayName);
