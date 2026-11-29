using System.Diagnostics;

namespace Modules.Users.Features.Tracing;

/// <summary>
/// The Users module's own trace source.
/// </summary>
/// <remarks>Registered with OpenTelemetry by name, via <c>UsersModuleRegistration.ActivitySourceName</c>.</remarks>
internal static class UsersActivitySource
{
    /// <summary>The source every Users span starts from.</summary>
    internal static readonly ActivitySource Instance = new("users");
}
