using Modules.Common.Domain;
using Modules.Projects.Domain.Enums;

namespace Modules.Projects.Domain.Entities;

/// <summary>
/// A user's membership of one project, and their role in it.
/// </summary>
/// <remarks>
/// <see cref="UserId"/> is a plain id with no foreign key: users live in another schema
/// (ADR-0007). Changed only through <see cref="Project"/>, which guards the rules.
/// </remarks>
public sealed class ProjectMember : IAuditableEntity
{
    internal ProjectMember(Guid projectId, string userId, ProjectRole role)
    {
        ProjectId = projectId;
        UserId = userId;
        Role = role;
    }

    /// <summary>Gets the project this membership belongs to.</summary>
    public Guid ProjectId { get; private set; }

    /// <summary>Gets the member's user id, as issued by the Users module.</summary>
    public string UserId { get; private set; }

    /// <summary>Gets the member's role in the project.</summary>
    public ProjectRole Role { get; private set; }

    /// <summary>Gets or sets when the user joined the project.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAtUtc { get; set; }

    internal void ChangeRole(ProjectRole role) => Role = role;
}
