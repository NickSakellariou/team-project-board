using Modules.Users.Domain.Entities;

namespace Modules.Users.Features.Features.Shared.Responses;

/// <summary>
/// Maps users to the shapes this module's endpoints return.
/// </summary>
/// <remarks>Shared, as five slices return a <see cref="UserResponse"/>; slice-only mapping lives in its <c>.Mapping.cs</c>.</remarks>
internal static class UserMappingExtensions
{
    /// <summary>Maps a user and their system roles to a response.</summary>
    public static UserResponse MapToResponse(this User user, IEnumerable<string> roles) =>
        new(user.Id, user.Email!, user.DisplayName, [.. roles]);
}
