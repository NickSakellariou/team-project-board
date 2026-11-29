namespace Modules.Users.Domain.Policies;

/// <summary>
/// The system-wide roles. Distinct from project roles (Owner / Member), which the
/// Projects module owns.
/// </summary>
/// <remarks>Strings, not an enum, because Identity stores role names as strings.</remarks>
public static class SystemRoles
{
    /// <summary>Can administer users. Not automatically a member of every project.</summary>
    public const string Admin = "Admin";

    /// <summary>An ordinary user. Every account gets this on registration.</summary>
    public const string User = "User";

    /// <summary>Gets every system role, for seeding.</summary>
    public static IReadOnlyList<string> All { get; } = [Admin, User];
}
