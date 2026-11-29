using Modules.Projects.Domain.Enums;

namespace Modules.Projects.Features.Features.Shared.Requests;

/// <summary>
/// The project role names a request may use.
/// </summary>
internal static class ProjectRoleNames
{
    /// <summary>Gets every valid role name, exactly as spelled.</summary>
    internal static IReadOnlyList<string> All { get; } = Enum.GetNames<ProjectRole>();

    /// <summary>Gets the validation message for an unknown role.</summary>
    internal static string UnknownRoleMessage { get; } = $"Role must be one of: {string.Join(", ", All)}.";

    /// <summary>Determines whether the name is a role, matched case-sensitively.</summary>
    /// <remarks>Why not Enum.TryParse: it also accepts "1" and "owner", slipping past the 400.</remarks>
    internal static bool IsKnown(string? role) =>
        role is not null && All.Contains(role, StringComparer.Ordinal);

    /// <summary>Converts a name that <see cref="IsKnown"/> accepted.</summary>
    internal static ProjectRole Parse(string role) => Enum.Parse<ProjectRole>(role);
}
