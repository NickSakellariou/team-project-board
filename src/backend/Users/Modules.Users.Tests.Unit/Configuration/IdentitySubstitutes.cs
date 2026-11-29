using Microsoft.AspNetCore.Identity;
using Modules.Users.Domain.Entities;
using NSubstitute;

namespace Modules.Users.Tests.Unit.Configuration;

/// <summary>
/// Builds substitutes for ASP.NET Core Identity's managers.
/// </summary>
/// <remarks>
/// The managers are classes, so a real constructor runs; only the store is needed, the rest
/// accept null. Works because the methods used are virtual.
/// </remarks>
internal static class IdentitySubstitutes
{
    /// <summary>Creates a substitute <see cref="UserManager{TUser}"/>.</summary>
    public static UserManager<User> UserManager() =>
        Substitute.For<UserManager<User>>(
            Substitute.For<IUserStore<User>>(),
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null);

    /// <summary>Creates a substitute <see cref="RoleManager{TRole}"/>.</summary>
    public static RoleManager<Role> RoleManager() =>
        Substitute.For<RoleManager<Role>>(
            Substitute.For<IRoleStore<Role>>(),
            null,
            null,
            null,
            null);

    /// <summary>Creates a user with the supplied id, and a matching email and name.</summary>
    public static User AUser(string id = "user-1", string displayName = "Nick") => new()
    {
        Id = id,
        Email = $"{id}@example.com",
        UserName = $"{id}@example.com",
        DisplayName = displayName
    };

    /// <summary>Creates a failed <see cref="IdentityResult"/> carrying one error.</summary>
    public static IdentityResult Failed(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });
}
