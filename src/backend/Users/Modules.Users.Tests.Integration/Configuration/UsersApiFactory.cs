using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Respawn;
using TeamProjectBoard.Host.Seeding;
using Testcontainers.PostgreSql;

namespace Modules.Users.Tests.Integration.Configuration;

/// <summary>
/// Starts the real application, in memory, against a throwaway Postgres container.
/// </summary>
/// <remarks>
/// A real database because EF's in-memory provider has no schemas, constraints or SQL. See
/// <c>docs/concepts/testing-strategy.md</c>.
/// </remarks>
public sealed class UsersApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>The key the application signs access tokens with; <c>TokenSecurityTests</c> forges tokens with it.</summary>
    public const string SigningKey = "integration-test-signing-key-long-enough-for-hmac-sha256";

    /// <summary>The issuer and audience the application expects.</summary>
    public const string TokenIssuer = "TeamProjectBoard";

    // Why a pinned tag: "latest" can move and break the suite overnight.
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("teamprojectboard_tests")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private Respawner? _respawner;
    private NpgsqlConnection? _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Development, so startup migrates and seeds the roles the tests rely on.
        builder.UseEnvironment(Environments.Development);

        builder.UseSetting("ConnectionStrings:teamprojectboard", _database.GetConnectionString());

        // What the AppHost would normally inject.
        builder.UseSetting("AuthConfiguration:Key", SigningKey);
        builder.UseSetting("AuthConfiguration:Issuer", TokenIssuer);
        builder.UseSetting("AuthConfiguration:Audience", TokenIssuer);
        builder.UseSetting("Seed:AdminEmail", TestUsers.AdminEmail);
        builder.UseSetting("Seed:AdminPassword", TestUsers.AdminPassword);
    }

    // Explicit, because WebApplicationFactory already has a DisposeAsync returning ValueTask.
    async Task IAsyncLifetime.InitializeAsync()
    {
        await _database.StartAsync();

        // Builds the host (migrations + seeding) before Respawn snapshots the schema.
        using var _ = CreateClient();

        _connection = new NpgsqlConnection(_database.GetConnectionString());
        await _connection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["users"],
            // Seeded configuration, not test data.
            TablesToIgnore = ["role", "role_claim", "migration_history"]
        });
    }

    /// <summary>
    /// Empties the data tables between tests and restores the seeded admin.
    /// </summary>
    /// <remarks>
    /// Deleting rows takes milliseconds; a new container takes seconds. The re-seed matters:
    /// Respawn also deletes the seeded admin.
    /// </remarks>
    public async Task ResetDatabaseAsync()
    {
        if (_respawner is null || _connection is null)
        {
            return;
        }

        await _respawner.ResetAsync(_connection);

        using var scope = Services.CreateScope();
        var seedService = scope.ServiceProvider.GetRequiredService<UserSeedService>();
        await seedService.SeedAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        await _database.DisposeAsync();
        await base.DisposeAsync();
    }
}
