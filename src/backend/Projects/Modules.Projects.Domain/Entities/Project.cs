using Modules.Common.Domain;
using Modules.Common.Domain.Results;
using Modules.Projects.Domain.Enums;
using Modules.Projects.Domain.Errors;

namespace Modules.Projects.Domain.Entities;

/// <summary>
/// A team project, and the users who belong to it.
/// </summary>
/// <remarks>
/// Members change only through the methods here, which hold the membership rules, so they
/// are testable without a database. Invariant: at least one <see cref="ProjectRole.Owner"/>.
/// </remarks>
public sealed class Project : IAuditableEntity
{
    /// <summary>The longest name allowed; the column and the validators share it.</summary>
    public const int NameMaxLength = 100;

    /// <summary>The longest description allowed.</summary>
    public const int DescriptionMaxLength = 2000;

    private readonly List<ProjectMember> _members = [];

    // Why private: Create is the only way in, so no project starts without an owner.
    private Project(Guid id, string name, string? description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    /// <summary>Gets the project's id.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the project's name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the project's optional description.</summary>
    public string? Description { get; private set; }

    /// <summary>Gets the project's members, owners included.</summary>
    public IReadOnlyCollection<ProjectMember> Members => _members;

    /// <inheritdoc />
    public DateTime CreatedAtUtc { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>
    /// Creates a project owned by the user creating it.
    /// </summary>
    /// <param name="name">The project's name.</param>
    /// <param name="description">An optional description.</param>
    /// <param name="ownerId">The creating user, who becomes its first owner.</param>
    /// <returns>The new project.</returns>
    public static Project Create(string name, string? description, string ownerId)
    {
        var project = new Project(Guid.NewGuid(), name, description);
        project._members.Add(new ProjectMember(project.Id, ownerId, ProjectRole.Owner));

        return project;
    }

    /// <summary>Gets the user's role in this project, or null if they are not a member.</summary>
    /// <param name="userId">The user to look up.</param>
    /// <returns>Their role, or <see langword="null"/>.</returns>
    public ProjectRole? RoleOf(string userId) => FindMember(userId)?.Role;

    /// <summary>Replaces the project's name and description.</summary>
    /// <param name="name">The new name.</param>
    /// <param name="description">The new description, or null to clear it.</param>
    public void UpdateDetails(string name, string? description)
    {
        Name = name;
        Description = description;
    }

    /// <summary>
    /// Adds a user to the project.
    /// </summary>
    /// <param name="userId">The user to add. Whether they exist is the caller's check.</param>
    /// <param name="role">The role to give them.</param>
    /// <returns>The new membership, or <c>Projects.AlreadyMember</c>.</returns>
    public Result<ProjectMember> AddMember(string userId, ProjectRole role)
    {
        if (FindMember(userId) is not null)
        {
            return ProjectErrors.AlreadyMember(userId);
        }

        var member = new ProjectMember(Id, userId, role);
        _members.Add(member);

        return member;
    }

    /// <summary>
    /// Removes a user from the project.
    /// </summary>
    /// <param name="userId">The member to remove.</param>
    /// <returns>Success, <c>Projects.MemberNotFound</c> or <c>Projects.LastOwner</c>.</returns>
    public Result<Success> RemoveMember(string userId)
    {
        var member = FindMember(userId);
        if (member is null)
        {
            return ProjectErrors.MemberNotFound(userId);
        }

        if (IsLastOwner(member))
        {
            return ProjectErrors.LastOwner();
        }

        _members.Remove(member);

        return Result.Success;
    }

    /// <summary>
    /// Changes a member's role.
    /// </summary>
    /// <param name="userId">The member whose role changes.</param>
    /// <param name="role">The new role.</param>
    /// <returns>The membership, <c>Projects.MemberNotFound</c> or <c>Projects.LastOwner</c>.</returns>
    public Result<ProjectMember> ChangeMemberRole(string userId, ProjectRole role)
    {
        var member = FindMember(userId);
        if (member is null)
        {
            return ProjectErrors.MemberNotFound(userId);
        }

        if (role != ProjectRole.Owner && IsLastOwner(member))
        {
            return ProjectErrors.LastOwner();
        }

        member.ChangeRole(role);

        return member;
    }

    /// <summary>
    /// Removes a member whose account was deleted.
    /// </summary>
    /// <param name="userId">The deleted user.</param>
    /// <returns>The member promoted to owner because none remained, or null if nobody was.</returns>
    /// <remarks>
    /// Bypasses the last-owner rule: the user is already gone. The longest-standing member
    /// takes over, so the project stays manageable. An empty project is the caller's to delete.
    /// </remarks>
    public ProjectMember? RemoveDeletedMember(string userId)
    {
        var member = FindMember(userId);
        if (member is null)
        {
            return null;
        }

        _members.Remove(member);

        if (_members.Count == 0 || _members.Exists(other => other.Role == ProjectRole.Owner))
        {
            return null;
        }

        // Why the user id as tie-break: two members can join in the same instant, and the
        // successor must not depend on load order.
        var successor = _members
            .OrderBy(other => other.CreatedAtUtc)
            .ThenBy(other => other.UserId, StringComparer.Ordinal)
            .First();

        successor.ChangeRole(ProjectRole.Owner);

        return successor;
    }

    private ProjectMember? FindMember(string userId) =>
        _members.Find(member => string.Equals(member.UserId, userId, StringComparison.Ordinal));

    private bool IsLastOwner(ProjectMember member) =>
        member.Role == ProjectRole.Owner &&
        _members.Count(other => other.Role == ProjectRole.Owner) == 1;
}
