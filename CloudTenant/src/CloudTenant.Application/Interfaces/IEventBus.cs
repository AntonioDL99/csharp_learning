using CloudTenant.Domain.Events;

namespace CloudTenant.Application.Interfaces;

public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : DomainEvent;
    void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : DomainEvent;
    void Unsubscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : DomainEvent;
}
