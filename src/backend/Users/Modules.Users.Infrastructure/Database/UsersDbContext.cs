using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Modules.Users.Domain.Tokens;
using Modules.Users.Domain.Users;

namespace Modules.Users.Infrastructure.Database;

/// <summary>
/// The Users module's database session.
/// </summary>
/// <remarks>
/// Brings Identity's seven tables. Permissions live in <c>role_claim</c>; <c>user_claim</c>,
/// <c>user_login</c> and <c>user_token</c> are unused. See <c>docs/concepts/ef-core-basics.md</c>.
/// </remarks>
public sealed class UsersDbContext(DbContextOptions<UsersDbContext> options)
    : IdentityDbContext<User, Role, string>(options)
{
    /// <summary>Gets the refresh tokens issued by this module.</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // First: the configuration below adjusts the Identity model it builds.
        base.OnModelCreating(builder);

        builder.HasDefaultSchema(DbConsts.Schema);

        builder.ApplyConfigurationsFromAssembly(typeof(UsersDbContext).Assembly);

        RenameIdentityTables(builder);
    }

    // Why: replaces Identity's AspNet* table names; the snake_case convention only fixes columns.
    private static void RenameIdentityTables(ModelBuilder builder)
    {
        builder.Entity<User>().ToTable("user");
        builder.Entity<Role>().ToTable("role");
        builder.Entity<IdentityUserRole<string>>().ToTable("user_role");
        builder.Entity<IdentityUserClaim<string>>().ToTable("user_claim");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("role_claim");
        builder.Entity<IdentityUserLogin<string>>().ToTable("user_login");
        builder.Entity<IdentityUserToken<string>>().ToTable("user_token");
    }
}
