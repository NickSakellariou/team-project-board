using Modules.Projects.Domain.Enums;

namespace Modules.Projects.Features.Features.Shared.Responses;

/// <summary>
/// A project as returned by this module's HTTP endpoints.
/// </summary>
/// <param name="Id">The project's id.</param>
/// <param name="Name">The project's name.</param>
/// <param name="Description">The project's description, if any.</param>
/// <param name="Role">The caller's own role in the project, so a UI knows what to offer.</param>
/// <param name="CreatedAtUtc">When the project was created.</param>
public sealed record ProjectResponse(
    Guid Id,
    string Name,
    string? Description,
    ProjectRole Role,
    DateTime CreatedAtUtc);
