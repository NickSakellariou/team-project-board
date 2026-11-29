using Microsoft.Extensions.DependencyInjection;
using Modules.Common.Domain.Handlers;

namespace Modules.Common.Application.Extensions;

/// <summary>
/// Registers a module's use-case handlers in the DI container by scanning its assembly.
/// </summary>
public static class HandlerRegistrationExtensions
{
    /// <summary>
    /// Finds every <see cref="IHandler"/> implementation in the assembly containing
    /// <paramref name="marker"/> and registers it against its own handler interface.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="marker">Any type from the assembly to scan.</param>
    /// <returns>The same service collection, for chaining.</returns>
    /// <remarks>
    /// Scoped, like the <c>DbContext</c> they use. The cost of scanning is that the wiring
    /// isn't greppable; <c>ConventionTests</c> guard the naming it relies on.
    /// </remarks>
    public static IServiceCollection RegisterHandlersFromAssemblyContaining(
        this IServiceCollection services,
        Type marker)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(marker);

        var handlerTypes = marker.Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IHandler)));

        foreach (var implementationType in handlerTypes)
        {
            // Register against the narrow interface (IRegisterUserHandler), not IHandler.
            var serviceType = implementationType.GetInterfaces()
                .FirstOrDefault(i => i != typeof(IHandler) && i.IsAssignableTo(typeof(IHandler)));

            if (serviceType is not null)
            {
                services.AddScoped(serviceType, implementationType);
            }
        }

        return services;
    }
}
