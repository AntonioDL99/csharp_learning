namespace CloudTenant.Domain.Entities;

public class AuditLog : BaseEntity
{
    public Guid? TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime Timestamp { get; set; }

    // BUG #24: Audit log tampering - no integrity hash
    public string? IntegrityHash { get; set; }

    // Navigation
    public virtual Tenant? Tenant { get; set; }
    public virtual User? User { get; set; }
}
