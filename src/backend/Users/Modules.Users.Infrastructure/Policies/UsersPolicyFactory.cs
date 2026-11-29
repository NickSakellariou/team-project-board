using Microsoft.AspNetCore.Authorization;
using Modules.Common.Infrastructure.Policies;
using Modules.Users.Domain.Policies;

namespace Modules.Users.Infrastructure.Policies;

/// <summary>
/// Declares the Users module's authorization policies.
/// </summary>
/// <remarks>Each policy requires a claim of the same name; roles get the claims at seed time.</remarks>
internal sealed class UsersPolicyFactory : IPolicyFactory
{
    /// <inheritdoc />
    public string ModuleName => "Users";

    /// <inheritdoc />
    public IReadOnlyDictionary<string, Action<AuthorizationPolicyBuilder>> GetPolicies() =>
        new Dictionary<string, Action<AuthorizationPolicyBuilder>>(StringComparer.Ordinal)
        {
            [UserPolicyConsts.Read] = policy => policy.RequireClaim(UserPolicyConsts.Read),
            [UserPolicyConsts.Create] = policy => policy.RequireClaim(UserPolicyConsts.Create),
            [UserPolicyConsts.Update] = policy => policy.RequireClaim(UserPolicyConsts.Update),
            [UserPolicyConsts.Delete] = policy => policy.RequireClaim(UserPolicyConsts.Delete)
        };
}
