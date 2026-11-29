namespace Modules.Common.Domain.Events;

/// <summary>
/// Tells every interested module that something happened, in process.
/// </summary>
/// <remarks>
/// The publisher doesn't know who listens, so a module can react to another without the
/// publisher depending on it. Not durable: no outbox, no retry.
/// </remarks>
public interface IEventPublisher
{
    /// <summary>
    /// Runs every registered <see cref="IEventHandler{TEvent}"/> for the event, one at a time.
    /// </summary>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <param name="event">The event to publish.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when every handler has run.</returns>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : notnull;
}
