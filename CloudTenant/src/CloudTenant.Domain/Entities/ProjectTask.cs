namespace CloudTenant.Domain.Entities;

public class ProjectTask : TenantEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskPriority Priority { get; set; }
    public TaskStatus Status { get; set; }
    public DateTime? DueDate { get; set; }
    public int EstimatedHours { get; set; }
    public int ActualHours { get; set; }

    public Guid ProjectId { get; set; }
    public Guid? AssigneeId { get; set; }

    // Version for optimistic concurrency
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation
    public virtual Project? Project { get; set; }
    public virtual User? Assignee { get; set; }
}

public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum TaskStatus
{
    Todo,
    InProgress,
    Review,
    Done,
    Cancelled
}
