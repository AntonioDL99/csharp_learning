namespace CloudTenant.Domain.Entities;

public class UsageRecord : BaseEntity
{
    public Guid TenantId { get; set; }
    public UsageType Type { get; set; }
    public long Quantity { get; set; }
    public DateTime RecordedAt { get; set; }
    public string? Metadata { get; set; }

    // BUG #5: Race condition - no concurrency control on usage metering
    public long RunningTotal { get; set; }

    // Navigation
    public virtual Tenant? Tenant { get; set; }
}

public enum UsageType
{
    ApiCall,
    StorageBytes,
    ComputeMinutes,
    UserSeat,
    ProjectCreation
}
