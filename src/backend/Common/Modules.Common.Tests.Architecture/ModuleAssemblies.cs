using System.Reflection;

namespace Modules.Common.Tests.Architecture;

/// <summary>
/// The assemblies under test, resolved through each project's AssemblyReference so a
/// rename is a compile error rather than a silently empty test.
/// </summary>
internal static class ModuleAssemblies
{
    internal static readonly Assembly CommonDomain = typeof(Common.Domain.Results.Error).Assembly;

    internal static readonly Assembly UsersDomain = Users.Domain.AssemblyReference.Assembly;
    internal static readonly Assembly UsersFeatures = Users.Features.AssemblyReference.Assembly;
    internal static readonly Assembly UsersInfrastructure = Users.Infrastructure.AssemblyReference.Assembly;
    internal static readonly Assembly UsersPublicApi = Users.PublicApi.AssemblyReference.Assembly;

    internal static readonly Assembly ProjectsDomain = Projects.Domain.AssemblyReference.Assembly;
    internal static readonly Assembly ProjectsFeatures = Projects.Features.AssemblyReference.Assembly;
    internal static readonly Assembly ProjectsInfrastructure = Projects.Infrastructure.AssemblyReference.Assembly;
    internal static readonly Assembly ProjectsPublicApi = Projects.PublicApi.AssemblyReference.Assembly;

    /// <summary>Every module, keyed by name. A new module adds itself here and the rules cover it.</summary>
    internal static readonly IReadOnlyDictionary<string, Module> Modules =
        new Dictionary<string, Module>(StringComparer.Ordinal)
        {
            ["Users"] = new("Users", UsersDomain, UsersFeatures, UsersInfrastructure, UsersPublicApi),
            ["Projects"] = new("Projects", ProjectsDomain, ProjectsFeatures, ProjectsInfrastructure, ProjectsPublicApi)
        };

    /// <summary>Every module's Features assembly, for the convention tests.</summary>
    internal static Assembly[] AllFeatures => [.. Modules.Values.Select(module => module.Features)];

    /// <summary>One module's four assemblies.</summary>
    internal sealed record Module(
        string Name,
        Assembly Domain,
        Assembly Features,
        Assembly Infrastructure,
        Assembly PublicApi)
    {
        /// <summary>Gets the root namespace, e.g. <c>Modules.Users</c>.</summary>
        internal string Namespace => $"Modules.{Name}";

        /// <summary>Gets all four assemblies.</summary>
        internal Assembly[] All => [Domain, Features, Infrastructure, PublicApi];

        /// <summary>Gets the namespaces another module must never depend on.</summary>
        internal string[] InternalNamespaces =>
            [$"{Namespace}.Domain", $"{Namespace}.Infrastructure", $"{Namespace}.Features"];
    }
}
