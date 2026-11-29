using Modules.Users.Domain.Entities;

namespace Modules.Users.Features.Features.RegisterUser;

/// <summary>
/// Maps a registration request to the account it creates.
/// </summary>
internal static class RegisterUserMappingExtensions
{
    /// <summary>Builds the new, not-yet-saved user. The password is set separately, by Identity.</summary>
    public static User MapToUser(this RegisterUserRequest request) =>
        new()
        {
            Id = Guid.NewGuid().ToString(),
            Email = request.Email,
            // Identity requires a UserName; we log in by email.
            UserName = request.Email,
            DisplayName = request.DisplayName
        };
}
