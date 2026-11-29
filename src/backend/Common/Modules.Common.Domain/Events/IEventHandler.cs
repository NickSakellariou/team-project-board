using System.Diagnostics.CodeAnalysis;

namespace Modules.Common.Domain.Events;

/// <summary>
/// Marker interface identifying an event handler, for the startup scan.
/// </summary>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Named after what it is, matching the modular-monolith template; it is never a delegate.")]
public interface IEventHandler;

/// <summary>
/// Reacts to one kind of event, published through <see cref="IEventPublisher"/>.
/// </summary>
/// <typeparam name="TEvent">The event handled.</typeparam>
/// <remarks>
/// No <c>IEvent</c> constraint: events that cross modules live in the publisher's PublicApi,
/// which may not reference Common. See <c>docs/concepts/modular-monolith.md</c>.
/// </remarks>
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix",
    Justification = "See the non-generic IEventHandler.")]
public interface IEventHandler<in TEvent> : IEventHandler
    where TEvent : notnull
{
    /// <summary>
    /// Handles the event.
    /// </summary>
    /// <param name="event">The event that happened.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the event has been handled.</returns>
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}
