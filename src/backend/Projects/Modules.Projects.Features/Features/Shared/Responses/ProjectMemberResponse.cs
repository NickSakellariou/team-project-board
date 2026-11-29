using Modules.Projects.Domain.Enums;

namespace Modules.Projects.Features.Features.Shared.Responses;

/// <summary>
/// A project member as returned by this module's HTTP endpoints.
/// </summary>
/// <param name="UserId">The member's user id.</param>
/// <param name="Email">The member's email address, from the Users module.</param>
/// <param name="DisplayName">The member's display name, from the Users module.</param>
/// <param name="Role">The member's role in the project.</param>
/// <param name="JoinedAtUtc">When they became a member.</param>
public sealed record ProjectMemberResponse(
    string UserId,
    string Email,
    string DisplayName,
    ProjectRole Role,
    DateTime JoinedAtUtc);
