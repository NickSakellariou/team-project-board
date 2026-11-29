namespace Modules.Projects.Domain.Enums;

/// <summary>
/// What a user may do within one project. Distinct from their system role (Admin / User).
/// </summary>
/// <remarks>Stored as its name, so reordering the members can't silently change anyone's role.</remarks>
public enum ProjectRole
{
    /// <summary>Can work with the project, but not manage it or its members.</summary>
    Member,

    /// <summary>Can manage the project, its members and their roles.</summary>
    Owner,
}
