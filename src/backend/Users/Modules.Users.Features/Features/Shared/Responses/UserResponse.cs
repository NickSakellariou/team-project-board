namespace Modules.Users.Features.Features.Shared.Responses;

/// <summary>
/// A user as returned by this module's HTTP endpoints.
/// </summary>
/// <param name="Id">The user's id.</param>
/// <param name="Email">The user's email address.</param>
/// <param name="DisplayName">The user's display name.</param>
/// <param name="Roles">The user's system roles.</param>
/// <remarks>
/// Never the entity, which would leak the password hash. Separate from <c>UserSummary</c>,
/// which is for other modules, not HTTP clients.
/// </remarks>
public sealed record UserResponse(string Id, string Email, string DisplayName, IReadOnlyList<string> Roles);
