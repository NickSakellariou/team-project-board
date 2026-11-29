using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Modules.Common.API.ErrorHandling;
using Serilog;

namespace Modules.Common.API;

/// <summary>
/// Web-API services shared by every module: OpenAPI, problem details, JSON options.
/// </summary>
public static class CommonApiDependencyInjection
{
    /// <summary>
    /// Adds Swagger, the global exception handler and shared JSON settings.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddCoreWebApiInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddEndpointsApiExplorer()
            .AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Team Project Board API",
                    Version = "v1"
                });

                // Gives Swagger UI its "Authorize" button. Documentation only.
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Paste the JWT only, without the 'Bearer ' prefix.",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "Bearer"
                });

                options.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer")] = []
                });
            });

        // Framework errors use the same problem-details shape as ours.
        services
            .AddExceptionHandler<GlobalExceptionHandler>()
            .AddProblemDetails();

        // Why: enums as names ("Admin"), not integers.
        services.Configure<JsonOptions>(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        return services;
    }

    /// <summary>
    /// Replaces the default logger with Serilog, configured from appsettings.
    /// </summary>
    /// <param name="builder">The host builder being configured.</param>
    public static void AddCoreHostLogging(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // From configuration, so levels and sinks change without a rebuild.
        builder.Host.UseSerilog((context, loggerConfiguration) =>
            loggerConfiguration.ReadFrom.Configuration(context.Configuration));
    }
}
