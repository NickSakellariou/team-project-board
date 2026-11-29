using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Common.Infrastructure.Database;

namespace Modules.Projects.Infrastructure.Database;

/// <summary>
/// Applies the Projects module's migrations.
/// </summary>
internal sealed class ProjectsDatabaseMigrator : IModuleDatabaseMigrator
{
    /// <inheritdoc />
    public async Task MigrateAsync(IServiceScope scope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);

        var dbContext = scope.ServiceProvider.GetRequiredService<ProjectsDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
