using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.API.Tracing;
using Modules.Common.Application.Extensions;
using Modules.Projects.Features.Features.Shared.Routes;
using Modules.Projects.Features.InternalApi;
using Modules.Projects.Features.InternalApi.Decorators;
using Modules.Projects.Features.Tracing;
using Modules.Projects.Infrastructure;
using Modules.Projects.PublicApi;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The Projects module's single registration entry point.
/// </summary>
/// <remarks>
/// The only thing the Host knows about this module. Needs <c>IUserModuleApi</c>, which
/// <c>AddUsersModule</c> registers.
/// </remarks>
public static class ProjectsModuleRegistration
{
    /// <summary>Gets the module's trace source name, for <c>AddCoreInfrastructure</c>.</summary>
    public static string ActivitySourceName => ProjectsActivitySource.Instance.Name;

    /// <summary>
    /// Registers everything the Projects module needs.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">Configuration holding the connection string.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddProjectsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProjectsInfrastructure(configuration);

        var marker = typeof(ProjectsModuleRegistration);

        services.RegisterApiEndpointsFromAssemblyContaining(marker);
        services.RegisterHandlersFromAssemblyContaining(marker);
        services.RegisterEventHandlersFromAssemblyContaining(marker);
        services.AddValidatorsFromAssembly(marker.Assembly, includeInternalTypes: true);

        // Scoped, like the handlers behind it; other modules get the traced decorator.
        services.AddScoped<ProjectModuleApi>();
        services.AddScoped<IProjectModuleApi, TracedProjectModuleApi>();

        services.AddSingleton<IModuleMiddlewareConfigurator, ProjectsMiddlewareConfigurator>();

        return services;
    }
}

/// <summary>
/// Adds the Projects module's tracing middleware to the pipeline.
/// </summary>
internal sealed class ProjectsMiddlewareConfigurator : IModuleMiddlewareConfigurator
{
    /// <inheritdoc />
    public IApplicationBuilder Configure(IApplicationBuilder app) =>
        app.UseMiddleware<ModuleTracingMiddleware>(ProjectsActivitySource.Instance, new PathString(RouteConsts.BasePath));
}
