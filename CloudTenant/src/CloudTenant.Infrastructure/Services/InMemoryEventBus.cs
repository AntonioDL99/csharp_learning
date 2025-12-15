using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Events;
using System.Collections.Concurrent;

namespace CloudTenant.Infrastructure.Services;

public class InMemoryEventBus : IEventBus
{
    private readonly ConcurrentDictionary<Type, List<Delegate>> _handlers = new();

    // BUG #11: Event processing out-of-order - no ordering guarantee
    private readonly ConcurrentQueue<(Type EventType, object Event)> _eventQueue = new();
    private readonly SemaphoreSlim _processingLock = new(1, 1);

    // BUG #10: Memory leak - handlers never cleaned up
    private static readonly List<Delegate> _globalHandlers = new();

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : DomainEvent
    {
        var eventType = typeof(TEvent);

        // BUG #11: Events are queued but processed in random order when concurrent
        _eventQueue.Enqueue((eventType, @event!));

        // Process events - but order is not guaranteed due to concurrent access
        await ProcessEventsAsync(cancellationToken);
    }

    private async Task ProcessEventsAsync(CancellationToken cancellationToken)
    {
        // BUG #11: Multiple threads can process events simultaneously
        // causing out-of-order execution
        if (!await _processingLock.WaitAsync(0, cancellationToken))
        {
            // Another thread is processing - events might be processed out of order
            return;
        }

        try
        {
            while (_eventQueue.TryDequeue(out var item))
            {
                if (_handlers.TryGetValue(item.EventType, out var handlers))
                {
                    foreach (var handler in handlers.ToList())
                    {
                        try
                        {
                            // BUG: No ordering guarantee, handlers execute in parallel conceptually
                            var task = (Task)handler.DynamicInvoke(item.Event)!;
                            await task;
                        }
                        catch (Exception)
                        {
                            // BUG #18: Error handling incomplete - exception swallowed
                            // Should log or handle the error properly
                        }
                    }
                }
            }
        }
        finally
        {
            _processingLock.Release();
        }
    }

    public void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : DomainEvent
    {
        var eventType = typeof(TEvent);

        _handlers.AddOrUpdate(
            eventType,
            _ => new List<Delegate> { handler },
            (_, list) =>
            {
                list.Add(handler);
                return list;
            });

        // BUG #10: Also add to static list causing memory leak
        _globalHandlers.Add(handler);
    }

    public void Unsubscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : DomainEvent
    {
        var eventType = typeof(TEvent);

        if (_handlers.TryGetValue(eventType, out var handlers))
        {
            handlers.Remove(handler);
        }

        // BUG #10: Never removed from _globalHandlers
    }
}
