namespace CloudTenant.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(string action, string entityType, Guid? entityId, object? oldValues, object? newValues, CancellationToken cancellationToken = default);
    Task<IEnumerable<AuditLogEntry>> GetLogsAsync(Guid? tenantId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
}

public record AuditLogEntry
{
    public Guid Id { get; init; }
    public Guid? TenantId { get; init; }
    public Guid? UserId { get; init; }
    public string Action { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public Guid? EntityId { get; init; }
    public string? OldValues { get; init; }
    public string? NewValues { get; init; }
    public DateTime Timestamp { get; init; }
}
