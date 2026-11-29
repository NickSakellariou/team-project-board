using System.Diagnostics;
using Modules.Projects.Features.Tracing;
using Modules.Projects.PublicApi;
using Modules.Projects.PublicApi.Contracts;

namespace Modules.Projects.Features.InternalApi.Decorators;

/// <summary>
/// Wraps <see cref="IProjectModuleApi"/> in a span, so a trace shows when another module calls Projects.
/// </summary>
/// <remarks>A decorator, so <see cref="ProjectModuleApi"/> stays free of tracing code.</remarks>
internal sealed class TracedProjectModuleApi(ProjectModuleApi inner) : IProjectModuleApi
{
    /// <inheritdoc />
    public async Task<ProjectMemberRole?> GetMemberRoleAsync(
        Guid projectId,
        string userId,
        CancellationToken cancellationToken)
    {
        using var activity = ProjectsActivitySource.Instance.StartActivity(
            $"{ProjectsActivitySource.Instance.Name}.api GetMemberRole");

        activity?.SetTag("module", ProjectsActivitySource.Instance.Name);
        activity?.SetTag("operation", "GetMemberRole");
        activity?.SetTag("project.id", projectId);

        try
        {
            var role = await inner.GetMemberRoleAsync(projectId, userId, cancellationToken);

            // "none" rather than a missing tag, so "callers who were refused" is a query.
            activity?.SetTag("project.member_role", role?.ToString() ?? "none");

            return role;
        }
        catch (Exception exception)
        {
            activity?.AddException(exception);
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }
}
