using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Modules.Common.Infrastructure.Logging;

namespace Modules.Common.Infrastructure.Policies;

/// <summary>
/// Collects every module's <see cref="IPolicyFactory"/> into the app's
/// <see cref="AuthorizationOptions"/>.
/// </summary>
/// <remarks>
/// An <c>IConfigureOptions</c>, because the factories are services that don't exist yet
/// when <c>AddAuthorization()</c> runs.
/// </remarks>
internal sealed class AuthorizationConfigureOptions(
    IEnumerable<IPolicyFactory> policyFactories,
    ILogger<AuthorizationConfigureOptions> logger)
    : IConfigureOptions<AuthorizationOptions>
{
    /// <inheritdoc />
    public void Configure(AuthorizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        foreach (var factory in policyFactories)
        {
            var policies = factory.GetPolicies();
            var policyCount = policies.Count;

            foreach (var (policyName, configurePolicy) in policies)
            {
                options.AddPolicy(policyName, configurePolicy);
            }

            logger.AuthorizationPoliciesRegistered(policyCount, factory.ModuleName);
        }
    }
}
