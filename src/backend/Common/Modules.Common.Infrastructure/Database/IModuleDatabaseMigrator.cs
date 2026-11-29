using Microsoft.Extensions.DependencyInjection;

namespace Modules.Common.Infrastructure.Database;

/// <summary>
/// Applies one module's pending EF Core migrations.
/// </summary>
/// <remarks>One per module, so the host can migrate every module without knowing them.</remarks>
public interface IModuleDatabaseMigrator
{
    /// <summary>
    /// Applies any migrations this module has not yet run.
    /// </summary>
    /// <param name="scope">A DI scope from which to resolve the module's DbContext.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the module's schema is up to date.</returns>
    Task MigrateAsync(IServiceScope scope, CancellationToken cancellationToken = default);
}
