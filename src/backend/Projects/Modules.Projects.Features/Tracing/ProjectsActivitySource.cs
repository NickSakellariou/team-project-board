using System.Diagnostics;

namespace Modules.Projects.Features.Tracing;

/// <summary>
/// The Projects module's own trace source.
/// </summary>
/// <remarks>Registered with OpenTelemetry by name, via <c>ProjectsModuleRegistration.ActivitySourceName</c>.</remarks>
internal static class ProjectsActivitySource
{
    /// <summary>The source every Projects span starts from.</summary>
    internal static readonly ActivitySource Instance = new("projects");
}
