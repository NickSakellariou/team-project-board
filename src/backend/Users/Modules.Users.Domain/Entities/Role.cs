using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;

namespace Modules.Users.Domain.Entities;

/// <summary>
/// A system-wide role. See <see cref="Policies.SystemRoles"/> for the values that exist.
/// </summary>
/// <remarks>Empty for now; our own type so fields can be added without touching every generic signature.</remarks>
[SuppressMessage("Major Code Smell", "S2094:Classes should not be empty",
    Justification = "Deriving from IdentityRole is what makes RoleManager<Role> strongly typed " +
                    "against this module. Using IdentityRole directly would work today but would " +
                    "put a framework type in every generic signature in the module, so adding a " +
                    "single field later becomes a change to all of them.")]
public sealed class Role : IdentityRole;
