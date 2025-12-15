namespace CloudTenant.Domain.Entities;

public class Project : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProjectStatus Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Guid OwnerId { get; set; }

    // Version for optimistic concurrency
    public int Version { get; set; }

    // Navigation
    public virtual User? Owner { get; set; }
    public virtual ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
    public virtual ICollection<ProjectFile> Files { get; set; } = new List<ProjectFile>();
}

public enum ProjectStatus
{
    Draft,
    Active,
    OnHold,
    Completed,
    Archived
}
