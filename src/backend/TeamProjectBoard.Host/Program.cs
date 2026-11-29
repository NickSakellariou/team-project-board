using Modules.Common.API;
using Modules.Common.API.Extensions;
using Modules.Common.Infrastructure.Database;
using Serilog;
using TeamProjectBoard.Host.Seeding;

// The composition root: the only file that knows every module. Registration order barely
// matters; pipeline order (second half) does.

var builder = WebApplication.CreateBuilder(args);

// Aspire defaults: health checks, service discovery, HTTP resilience.
builder.AddServiceDefaults();

// Early, so startup itself is logged.
builder.AddCoreHostLogging();

// Swagger, problem details, the global exception handler.
builder.Services.AddCoreWebApiInfrastructure();

// Authentication, authorization and telemetry, including each module's own trace source.
builder.Services.AddCoreInfrastructure(
    builder.Configuration,
    UsersModuleRegistration.ActivitySourceName,
    ProjectsModuleRegistration.ActivitySourceName);

// One line per module.
builder.Services
    .AddUsersModule(builder.Configuration)
    .AddProjectsModule(builder.Configuration);

builder.Services.AddScoped<UserSeedService>();

// CORS for the React dev server. Production needs a policy naming real origins.
const string DevCorsPolicy = "DevCors";

if (builder.Environment.IsDevelopment())
{
#pragma warning disable S5122 // Restrict CORS to trusted origins
    // Development only: the Vite dev server's port changes.
    builder.Services.AddCors(options =>
        options.AddPolicy(DevCorsPolicy, policy => policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod()));
#pragma warning restore S5122
}

var app = builder.Build();

app.MapDefaultEndpoints();

// Development only. In production these are deploy steps, so instances don't race.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    await scope.MigrateModuleDatabasesAsync();

    var seedService = scope.ServiceProvider.GetRequiredService<UserSeedService>();
    await seedService.SeedAsync();
}

// The request pipeline: runs in the order written.

// First, so it catches exceptions from everything below.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors(DevCorsPolicy);
}

// One line per request instead of ASP.NET Core's several.
app.UseSerilogRequestLogging();

// Authentication first: authorization needs the user it sets.
app.UseAuthentication();
app.UseAuthorization();

// Each module's middleware (today: tracing). After routing, so spans can name the route.
app.UseModuleMiddlewares();

// Finds every IApiEndpoint in every module.
app.MapApiEndpoints();

await app.RunAsync();

/// <summary>
/// Makes the generated Program class public for <c>WebApplicationFactory&lt;Program&gt;</c>.
/// </summary>
#pragma warning disable S1118 // Utility classes should not have public constructors
// The class is compiler-generated; it can't be made static here.
public partial class Program;
#pragma warning restore S1118
