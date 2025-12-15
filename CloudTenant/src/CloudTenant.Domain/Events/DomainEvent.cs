namespace CloudTenant.Domain.Events;

public abstract record DomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
    public Guid? TenantId { get; init; }
}

public record TenantCreatedEvent(Guid TenantId, string Name, string Subdomain) : DomainEvent
{
    public new Guid? TenantId => base.TenantId ?? TenantId;
}

public record TenantDeactivatedEvent(Guid TenantId, string Reason) : DomainEvent;

public record UserCreatedEvent(Guid UserId, Guid TenantId, string Email) : DomainEvent;

public record ProjectCreatedEvent(Guid ProjectId, Guid TenantId, string Name) : DomainEvent;

public record UsageRecordedEvent(Guid TenantId, string UsageType, long Quantity) : DomainEvent;

public record InvoicePaidEvent(Guid InvoiceId, Guid TenantId, decimal Amount) : DomainEvent;
