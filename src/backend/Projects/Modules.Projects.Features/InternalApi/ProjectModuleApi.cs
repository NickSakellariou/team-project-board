using Modules.Projects.Domain.Enums;
using Modules.Projects.Features.Features.GetMemberRole;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;

namespace Modules.Projects.Features.InternalApi;

/// <summary>
/// Implements <see cref="IProjectModuleApi"/> for in-process callers.
/// </summary>
/// <remarks>
/// A facade: each method is a handler-only slice, and this class only translates to the
/// contract types. Internal: other modules see only the interface.
/// </remarks>
internal sealed class ProjectModuleApi(IGetMemberRoleHandler getMemberRoleHandler) : IProjectModuleApi
{
    /// <inheritdoc />
    public async Task<ProjectMemberRole?> GetMemberRoleAsync(
        Guid projectId,
        string userId,
        CancellationToken cancellationToken)
    {
        var result = await getMemberRoleHandler.HandleAsync(projectId, userId, cancellationToken);

        // Why null for any error: the contract can't carry Result, which lives in Common.
        if (result.IsError)
        {
            return null;
        }

        return result.Value switch
        {
            ProjectRole.Owner => ProjectMemberRole.Owner,
            _ => ProjectMemberRole.Member
        };
    }
}
