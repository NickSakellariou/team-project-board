using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Modules.Common.Domain;

namespace Modules.Common.Infrastructure.Database;

/// <summary>
/// Stamps <see cref="IAuditableEntity.CreatedAtUtc"/> and
/// <see cref="IAuditableEntity.UpdatedAtUtc"/> as changes are saved.
/// </summary>
/// <remarks>
/// So no handler has to remember to. Stateless, so registered as a singleton.
/// </remarks>
public sealed class AuditableInterceptor : SaveChangesInterceptor
{
    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        if (eventData.Context is not null)
        {
            ApplyTimestamps(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        if (eventData.Context is not null)
        {
            ApplyTimestamps(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    private static void ApplyTimestamps(DbContext context)
    {
        // Why UTC: the server's time zone is arbitrary; the frontend converts.
        var timestamp = DateTime.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries<IAuditableEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAtUtc = timestamp;
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAtUtc = timestamp;

                    // Why: keeps created_at_utc out of the UPDATE.
                    entry.Property(nameof(IAuditableEntity.CreatedAtUtc)).IsModified = false;
                    break;

                default:
                    break;
            }
        }
    }
}
