using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Modules.Common.Infrastructure.Configuration;
using Modules.Common.Infrastructure.Policies;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Cross-cutting infrastructure: authentication, authorization and telemetry.
/// </summary>
public static class CommonInfrastructureDependencyInjection
{
    /// <summary>
    /// Adds JWT authentication, module-contributed authorization policies and OpenTelemetry.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">Configuration holding the <c>AuthConfiguration</c> section.</param>
    /// <param name="activitySourceNames">Module activity sources to include in tracing.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddCoreInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        params string[] activitySourceNames)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddMemoryCache();

        services.AddJwtAuthentication(configuration);
        services.AddClaimsAuthorization();
        services.AddHostOpenTelemetry(activitySourceNames);

        return services;
    }

    private static void AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AuthConfiguration>()
            .Bind(configuration.GetSection(nameof(AuthConfiguration)))
            // Why: a missing key fails startup instead of the first login.
            .Validate(auth => !string.IsNullOrWhiteSpace(auth.Key), "AuthConfiguration:Key must be configured.")
            .Validate(auth => !string.IsNullOrWhiteSpace(auth.Issuer), "AuthConfiguration:Issuer must be configured.")
            .Validate(auth => !string.IsNullOrWhiteSpace(auth.Audience), "AuthConfiguration:Audience must be configured.")
            .ValidateOnStart();

        var signingKey = configuration["AuthConfiguration:Key"]
                         ?? throw new InvalidOperationException("AuthConfiguration:Key is not configured.");

        // Why a 5s ClockSkew: the 5-minute default stretches every token's lifetime.
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidIssuer = configuration["AuthConfiguration:Issuer"],
            ValidAudience = configuration["AuthConfiguration:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ClockSkew = TimeSpan.FromSeconds(5)
        };

        // Shared with the refresh flow, which clones it without the lifetime check.
        services.AddSingleton(tokenValidationParameters);

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options => options.TokenValidationParameters = tokenValidationParameters);
    }

    private static void AddClaimsAuthorization(this IServiceCollection services)
    {
        services.AddSingleton<IConfigureOptions<AuthorizationOptions>, AuthorizationConfigureOptions>();
        services.AddAuthorization();
    }

    private static void AddHostOpenTelemetry(this IServiceCollection services, params string[] activitySourceNames)
    {
        services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("TeamProjectBoard"))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    // Puts each SQL query in the trace.
                    .AddNpgsql();

                if (activitySourceNames.Length > 0)
                {
                    tracing.AddSource(activitySourceNames);
                }

                tracing.AddOtlpExporter();
            });
    }
}
