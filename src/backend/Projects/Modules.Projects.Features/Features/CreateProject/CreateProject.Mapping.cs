using Modules.Projects.Domain.Entities;

namespace Modules.Projects.Features.Features.CreateProject;

/// <summary>
/// Maps a create request to the project it creates.
/// </summary>
internal static class CreateProjectMappingExtensions
{
    /// <summary>Builds the new project, owned by the caller.</summary>
    public static Project MapToProject(this CreateProjectRequest request, string callerId) =>
        Project.Create(request.Name, request.Description, callerId);
}
