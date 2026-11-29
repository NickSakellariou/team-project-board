using Microsoft.AspNetCore.Identity;
using Modules.Common.Domain;

namespace Modules.Users.Domain.Entities;

/// <summary>
/// A person with an account.
/// </summary>
/// <remarks>
/// <see cref="IdentityUser"/> supplies the account columns (see
/// <c>docs/concepts/aspnet-core-identity.md</c>); we add a display name and auditing. No
/// navigation to other modules: they reference users by id.
/// </remarks>
public sealed class User : IdentityUser, IAuditableEntity
{
    /// <summary>Gets or sets the user's display name.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <inheritdoc />
    public DateTime CreatedAtUtc { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAtUtc { get; set; }
}
