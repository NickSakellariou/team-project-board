using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Modules.Common.API.Abstractions;
using Modules.Common.API.Extensions;
using Modules.Common.API.Tracing;
using Modules.Common.Application.Extensions;
using Modules.Users.Features.Features.Shared.Routes;
using Modules.Users.Features.InternalApi;
using Modules.Users.Features.InternalApi.Decorators;
using Modules.Users.Features.Tracing;
using Modules.Users.Infrastructure;
using Modules.Users.PublicApi;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// The Users module's single registration entry point.
/// </summary>
/// <remarks>
/// The only thing the Host knows about this module. Slices are found by assembly scans.
/// </remarks>
public static class UsersModuleRegistration
{
    /// <summary>Gets the module's trace source name, for <c>AddCoreInfrastructure</c>.</summary>
    public static string ActivitySourceName => UsersActivitySource.Instance.Name;

    /// <summary>
    /// Registers everything the Users module needs.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configuration">Configuration holding the connection string and auth settings.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddUsersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddUsersInfrastructure(configuration);

        var marker = typeof(UsersModuleRegistration);

        services.RegisterApiEndpointsFromAssemblyContaining(marker);
        services.RegisterHandlersFromAssemblyContaining(marker);
        services.RegisterEventHandlersFromAssemblyContaining(marker);
        services.AddValidatorsFromAssembly(marker.Assembly, includeInternalTypes: true);

        // Scoped, like the handlers behind it; other modules get the traced decorator.
        services.AddScoped<UserModuleApi>();
        services.AddScoped<IUserModuleApi, TracedUserModuleApi>();

        services.AddSingleton<IModuleMiddlewareConfigurator, UsersMiddlewareConfigurator>();

        return services;
    }
}

/// <summary>
/// Adds the Users module's tracing middleware to the pipeline.
/// </summary>
internal sealed class UsersMiddlewareConfigurator : IModuleMiddlewareConfigurator
{
    /// <inheritdoc />
    public IApplicationBuilder Configure(IApplicationBuilder app) =>
        app.UseMiddleware<ModuleTracingMiddleware>(UsersActivitySource.Instance, new PathString(RouteConsts.BasePath));
}
