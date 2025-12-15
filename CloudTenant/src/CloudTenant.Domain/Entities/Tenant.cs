namespace CloudTenant.Domain.Entities;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public TenantStatus Status { get; set; }
    public string? DatabaseName { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? DeactivatedAt { get; set; }

    // Subscription info
    public SubscriptionPlan Plan { get; set; }
    public DateTime SubscriptionStartDate { get; set; }
    public DateTime? SubscriptionEndDate { get; set; }
    public decimal MonthlyRate { get; set; }

    // Limits
    public int MaxUsers { get; set; }
    public int MaxProjects { get; set; }
    public long MaxStorageBytes { get; set; }

    // Usage tracking
    public int CurrentUserCount { get; set; }
    public int CurrentProjectCount { get; set; }
    public long CurrentStorageUsed { get; set; }

    // Navigation
    public virtual ICollection<User> Users { get; set; } = new List<User>();
    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public virtual ICollection<UsageRecord> UsageRecords { get; set; } = new List<UsageRecord>();
}

public enum TenantStatus
{
    Pending,
    Active,
    Suspended,
    Deactivated
}

public enum SubscriptionPlan
{
    Free,
    Starter,
    Professional,
    Enterprise
}
