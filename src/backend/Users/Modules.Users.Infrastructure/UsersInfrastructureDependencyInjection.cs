using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Common.Infrastructure.Database;
using Modules.Common.Infrastructure.Policies;
using Modules.Users.Domain.Authentication;
using Modules.Users.Domain.Entities;
using Modules.Users.Infrastructure.Authorization;
using Modules.Users.Infrastructure.Database;
using Modules.Users.Infrastructure.Policies;

namespace Modules.Users.Infrastructure;

/// <summary>
/// Registers the Users module's infrastructure: database, Identity and authentication.
/// </summary>
public static class UsersInfrastructureDependencyInjection
{
    /// <summary>The connection string name, declared by the Aspire AppHost.</summary>
    private const string ConnectionStringName = "teamprojectboard";

    /// <summary>
    /// Adds the Users DbContext, ASP.NET Core Identity and the authentication service.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">Configuration holding the connection string.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddUsersInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddUsersDatabase(configuration);
        services.AddUsersIdentity();

        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IPolicyFactory, UsersPolicyFactory>();
        services.AddScoped<IModuleDatabaseMigrator, UsersDatabaseMigrator>();

        return services;
    }

    private static void AddUsersDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' was not found. " +
                "Run the application through TeamProjectBoard.AppHost, which injects it.");

        // Singleton is fine: the interceptor is stateless.
        services.AddSingleton<AuditableInterceptor>();

        services.AddDbContext<UsersDbContext>((provider, options) =>
        {
            options
                .UseNpgsql(connectionString, npgsql =>
                    // Per-module history table, or modules would see each other's migrations.
                    npgsql.MigrationsHistoryTable(DbConsts.MigrationHistoryTable, DbConsts.Schema))
                .AddInterceptors(provider.GetRequiredService<AuditableInterceptor>())
                // Why: PascalCase columns would need quoting in every hand-written Postgres query.
                .UseSnakeCaseNamingConvention();
        });
    }

    private static void AddUsersIdentity(this IServiceCollection services)
    {
        // Why AddIdentityCore: AddIdentity adds cookie auth, which answers 401s with login redirects.
        services
            .AddIdentityCore<User>(options =>
            {
                // Deliberately modest: length beats character-class rules.
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;

                // The email is the login identifier.
                options.User.RequireUniqueEmail = true;

                // Blunts password guessing.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<Role>()
            .AddEntityFrameworkStores<UsersDbContext>()
            // For password-reset and confirmation tokens; unrelated to our JWTs.
            .AddDefaultTokenProviders();
    }
}
