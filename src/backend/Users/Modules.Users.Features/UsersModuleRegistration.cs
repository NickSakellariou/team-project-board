using FluentValidation;
using Microsoft.Extensions.Configuration;
using Modules.Common.API.Extensions;
using Modules.Common.Application.Extensions;
using Modules.Users.Features.InternalApi;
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
        services.AddValidatorsFromAssembly(marker.Assembly, includeInternalTypes: true);

        // Scoped, like the UsersDbContext it uses.
        services.AddScoped<IUserModuleApi, UserModuleApi>();

        return services;
    }
}
