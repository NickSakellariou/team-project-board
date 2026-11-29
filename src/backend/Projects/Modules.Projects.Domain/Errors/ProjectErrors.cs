using Modules.Common.Domain.Results;

namespace Modules.Projects.Domain.Errors;

/// <summary>
/// Every failure the Projects module can return.
/// </summary>
/// <remarks>
/// In Domain because <c>Project</c> and the handlers both raise them. Failures not about
/// projects belong in <see cref="Modules.Common.Domain.Errors.RequestErrors"/>.
/// </remarks>
public static class ProjectErrors
{
    private const string Prefix = "Projects";

    /// <summary>The project does not exist, or the caller is not a member of it.</summary>
    /// <remarks>One error for both, so outsiders can't probe which project ids exist.</remarks>
    public static Error NotFound(Guid projectId) =>
        Error.NotFound($"{Prefix}.{nameof(NotFound)}", $"Project '{projectId}' was not found.");

    /// <summary>The caller is a member, but the action needs an owner.</summary>
    public static Error NotOwner() =>
        Error.Forbidden($"{Prefix}.{nameof(NotOwner)}", "Only a project owner can do this.");

    /// <summary>The user being added has no account.</summary>
    public static Error UserNotFound(string userId) =>
        Error.NotFound($"{Prefix}.{nameof(UserNotFound)}", $"User '{userId}' was not found.");

    /// <summary>The user being added already belongs to the project.</summary>
    public static Error AlreadyMember(string userId) =>
        Error.Conflict($"{Prefix}.{nameof(AlreadyMember)}", $"User '{userId}' is already a member of this project.");

    /// <summary>The user named is not a member of the project.</summary>
    public static Error MemberNotFound(string userId) =>
        Error.NotFound($"{Prefix}.{nameof(MemberNotFound)}", $"User '{userId}' is not a member of this project.");

    /// <summary>The change would leave the project with no owner.</summary>
    /// <remarks>Otherwise nobody could manage or delete it.</remarks>
    public static Error LastOwner() =>
        Error.Conflict($"{Prefix}.{nameof(LastOwner)}", "A project must keep at least one owner.");
}
