using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Modules.Common.Application.Events;
using Modules.Common.Application.Extensions;
using Modules.Common.Domain.Events;

namespace Modules.Common.Tests.Unit.Events;

/// <summary>
/// Covers <see cref="EventPublisher"/> and the scan that registers event handlers.
/// </summary>
/// <remarks>The order and the fail-fast behaviour matter: handlers share the request's DbContexts.</remarks>
public class EventPublisherTests
{
    [Fact]
    public async Task PublishAsync_RunsEveryHandlerInRegistrationOrder()
    {
        var calls = new List<string>();
        var publisher = PublisherWith(new RecordingHandler("first", calls), new RecordingHandler("second", calls));

        await publisher.PublishAsync(new SomethingHappened(42), CancellationToken.None);

        Assert.Equal(["first:42", "second:42"], calls);
    }

    [Fact]
    public async Task PublishAsync_DoesNothing_WithNoHandlers()
    {
        var publisher = PublisherWith();

        // A module may publish before anything listens; that must not be an error.
        var exception = await Record.ExceptionAsync(
            () => publisher.PublishAsync(new SomethingHappened(1), CancellationToken.None));

        Assert.Null(exception);
    }

    [Fact]
    public async Task PublishAsync_StopsAndThrows_WhenAHandlerFails()
    {
        var calls = new List<string>();
        var publisher = PublisherWith(new FailingHandler(), new RecordingHandler("after", calls));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => publisher.PublishAsync(new SomethingHappened(1), CancellationToken.None));

        // Sequential, not Task.WhenAll: later handlers don't run against a broken state.
        Assert.Empty(calls);
    }

    [Fact]
    public void RegisterEventHandlersFromAssemblyContaining_RegistersHandlersAndAPublisher()
    {
        var services = new ServiceCollection();

        services.RegisterEventHandlersFromAssemblyContaining(typeof(EventPublisherTests));

        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IEventHandler<SomethingHappened>) &&
            descriptor.ImplementationType == typeof(ScannedHandler));
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IEventPublisher));
    }

    [Fact]
    public void RegisterEventHandlersFromAssemblyContaining_AddsOnePublisher_WhenCalledByEveryModule()
    {
        var services = new ServiceCollection();

        services.RegisterEventHandlersFromAssemblyContaining(typeof(EventPublisherTests));
        services.RegisterEventHandlersFromAssemblyContaining(typeof(EventPublisherTests));

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IEventPublisher));
    }

    private static EventPublisher PublisherWith(params IEventHandler<SomethingHappened>[] handlers)
    {
        var services = new ServiceCollection();
        foreach (var handler in handlers)
        {
            services.AddSingleton(handler);
        }

        return new EventPublisher(services.BuildServiceProvider(), NullLogger<EventPublisher>.Instance);
    }

    internal sealed record SomethingHappened(int Value);

    private sealed class RecordingHandler(string name, List<string> calls) : IEventHandler<SomethingHappened>
    {
        public Task HandleAsync(SomethingHappened @event, CancellationToken cancellationToken)
        {
            calls.Add($"{name}:{@event.Value}");
            return Task.CompletedTask;
        }
    }

    private sealed class FailingHandler : IEventHandler<SomethingHappened>
    {
        public Task HandleAsync(SomethingHappened @event, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Handler failed.");
    }

    // Found by the assembly scan in the registration tests above.
    internal sealed class ScannedHandler : IEventHandler<SomethingHappened>
    {
        public Task HandleAsync(SomethingHappened @event, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
