using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Modules.Common.Infrastructure.Database;
using Modules.Projects.Infrastructure.Database;

namespace Modules.Projects.Infrastructure;

/// <summary>
/// Registers the Projects module's infrastructure: its database.
/// </summary>
public static class ProjectsInfrastructureDependencyInjection
{
    /// <summary>The connection string name, declared by the Aspire AppHost.</summary>
    private const string ConnectionStringName = "teamprojectboard";

    /// <summary>
    /// Adds the Projects DbContext and its migrator.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">Configuration holding the connection string.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddProjectsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' was not found. " +
                "Run the application through TeamProjectBoard.AppHost, which injects it.");

        // Try: the Users module may already have registered it.
        services.TryAddSingleton<AuditableInterceptor>();

        services.AddDbContext<ProjectsDbContext>((provider, options) =>
        {
            options
                .UseNpgsql(connectionString, npgsql =>
                    // Per-module history table, or modules would see each other's migrations.
                    npgsql.MigrationsHistoryTable(DbConsts.MigrationHistoryTable, DbConsts.Schema))
                .AddInterceptors(provider.GetRequiredService<AuditableInterceptor>())
                .UseSnakeCaseNamingConvention();
        });

        services.AddScoped<IModuleDatabaseMigrator, ProjectsDatabaseMigrator>();

        return services;
    }
}
