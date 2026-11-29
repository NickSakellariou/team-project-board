using Microsoft.AspNetCore.Authorization;

namespace Modules.Common.Infrastructure.Policies;

/// <summary>
/// Supplies the authorization policies owned by one module.
/// </summary>
/// <remarks>
/// Lets each module own its permissions instead of listing them in <c>Program.cs</c>.
/// Collected by <see cref="AuthorizationConfigureOptions"/>.
/// </remarks>
public interface IPolicyFactory
{
    /// <summary>Gets the module's name, used only for startup logging.</summary>
    string ModuleName { get; }

    /// <summary>
    /// Gets this module's policies, keyed by policy name.
    /// </summary>
    /// <returns>A map of policy name to the builder action that configures it.</returns>
    IReadOnlyDictionary<string, Action<AuthorizationPolicyBuilder>> GetPolicies();
}
