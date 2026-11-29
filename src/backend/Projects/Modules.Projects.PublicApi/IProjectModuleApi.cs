using Modules.Projects.PublicApi.Contracts;

namespace Modules.Projects.PublicApi;

/// <summary>
/// The only way another module may ask the Projects module a question.
/// </summary>
/// <remarks>Deliberately narrow: every method is a promise to other modules.</remarks>
public interface IProjectModuleApi
{
    /// <summary>
    /// Gets a user's role in a project.
    /// </summary>
    /// <param name="projectId">The project to check.</param>
    /// <param name="userId">The user to check.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>Their role, or <see langword="null"/> if the project doesn't exist or they aren't in it.</returns>
    /// <remarks>One answer for both, so callers can't tell an unknown project from a private one.</remarks>
    Task<ProjectMemberRole?> GetMemberRoleAsync(Guid projectId, string userId, CancellationToken cancellationToken);
}
