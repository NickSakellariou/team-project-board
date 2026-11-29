namespace Modules.Projects.PublicApi.Contracts;

/// <summary>
/// A user's role in a project, as other modules see it.
/// </summary>
/// <remarks>Its own type, not the domain enum: PublicApi references nothing (ADR-0001).</remarks>
public enum ProjectMemberRole
{
    /// <summary>Can work with the project's boards, but not manage the project.</summary>
    Member,

    /// <summary>Can manage the project, its members and its board configuration.</summary>
    Owner,
}
