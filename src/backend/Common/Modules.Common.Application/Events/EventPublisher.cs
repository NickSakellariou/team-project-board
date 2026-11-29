using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Modules.Common.Application.Logging;
using Modules.Common.Domain.Events;

namespace Modules.Common.Application.Events;

/// <summary>
/// Publishes events to their handlers in the current DI scope.
/// </summary>
/// <remarks>
/// Sequential on purpose: handlers share the request's scoped DbContexts, which aren't
/// thread-safe. A failing handler throws, and later handlers don't run.
/// </remarks>
public sealed class EventPublisher(
    IServiceProvider serviceProvider,
    ILogger<EventPublisher> logger) : IEventPublisher
{
    /// <inheritdoc />
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        var handlers = serviceProvider.GetServices<IEventHandler<TEvent>>().ToList();

        logger.EventPublished(typeof(TEvent).Name, handlers.Count);

        foreach (var handler in handlers)
        {
            await handler.HandleAsync(@event, cancellationToken);
        }
    }
}
