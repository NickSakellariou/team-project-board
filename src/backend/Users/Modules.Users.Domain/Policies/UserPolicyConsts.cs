namespace Modules.Users.Domain.Policies;

/// <summary>
/// The permissions the Users module defines.
/// </summary>
/// <remarks>
/// Claims, not roles, so which roles carry them is configuration. Prefixed per module
/// (<c>users:</c>) so they can't collide. See ADR-0009.
/// </remarks>
public static class UserPolicyConsts
{
    /// <summary>Read any user's details, not just your own.</summary>
    public const string Read = "users:read";

    /// <summary>Create users administratively.</summary>
    public const string Create = "users:create";

    /// <summary>Modify any user, including their system role.</summary>
    public const string Update = "users:update";

    /// <summary>Delete a user.</summary>
    public const string Delete = "users:delete";

    /// <summary>Gets every permission this module defines.</summary>
    public static IReadOnlyList<string> All { get; } = [Read, Create, Update, Delete];
}
