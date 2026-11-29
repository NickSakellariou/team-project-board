// Local development only: starts Postgres and the API and wires them together. Never
// deployed. See docs/concepts/aspire.md.

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    // Why a named volume: keeps the data across restarts.
    .WithDataVolume("team-project-board-postgres-data")
    .WithPgAdmin();

// Reference the database, not the server, so the connection string names it.
var database = postgres.AddDatabase("teamprojectboard");

// Development-only signing key. Here, not in appsettings, because appsettings is deployed.
// Production reads AuthConfiguration__Key from a secret store; this value is public.
const string DevelopmentSigningKey = "development-only-signing-key-not-for-any-real-environment";

builder.AddProject<Projects.TeamProjectBoard_Host>("api")
    // "__" maps to ":" in configuration keys.
    .WithEnvironment("AuthConfiguration__Key", DevelopmentSigningKey)
    .WithEnvironment("Seed__AdminEmail", "admin@teamprojectboard.local")
    .WithEnvironment("Seed__AdminPassword", "Admin123!")
    // Injects ConnectionStrings__teamprojectboard, so it's never committed.
    .WithReference(database)
    // Otherwise the API migrates before Postgres is listening, and crashes.
    .WaitFor(database);

await builder.Build().RunAsync();
