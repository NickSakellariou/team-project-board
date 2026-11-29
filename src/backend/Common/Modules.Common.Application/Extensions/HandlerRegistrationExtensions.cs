using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Modules.Common.Application.Events;
using Modules.Common.Domain.Events;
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

    /// <summary>
    /// Finds every <see cref="IEventHandler"/> in the assembly containing
    /// <paramref name="marker"/>, registers it against each event it handles, and makes sure
    /// an <see cref="IEventPublisher"/> exists.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="marker">Any type from the assembly to scan.</param>
    /// <returns>The same service collection, for chaining.</returns>
    /// <remarks>Scoped, so a handler shares the publishing request's scope.</remarks>
    public static IServiceCollection RegisterEventHandlersFromAssemblyContaining(
        this IServiceCollection services,
        Type marker)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(marker);

        // Try: every module calls this, and one publisher serves them all.
        services.TryAddScoped<IEventPublisher, EventPublisher>();

        var handlerTypes = marker.Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IEventHandler)));

        foreach (var implementationType in handlerTypes)
        {
            var eventHandlerInterfaces = implementationType.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEventHandler<>));

            foreach (var serviceType in eventHandlerInterfaces)
            {
                services.AddScoped(serviceType, implementationType);
            }
        }

        return services;
    }
}
