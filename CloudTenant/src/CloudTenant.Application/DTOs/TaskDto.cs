namespace CloudTenant.Application.DTOs;

public record TaskDto
{
    public Guid Id { get; init; }
    public Guid ProjectId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Priority { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime? DueDate { get; init; }
    public int EstimatedHours { get; init; }
    public int ActualHours { get; init; }
    public Guid? AssigneeId { get; init; }
    public string? AssigneeName { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record CreateTaskRequest
{
    public Guid ProjectId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Priority { get; init; } = "Medium";
    public DateTime? DueDate { get; init; }
    public int EstimatedHours { get; init; }
    public Guid? AssigneeId { get; init; }
}

public record UpdateTaskRequest
{
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? Priority { get; init; }
    public string? Status { get; init; }
    public DateTime? DueDate { get; init; }
    public int? EstimatedHours { get; init; }
    public int? ActualHours { get; init; }
    public Guid? AssigneeId { get; init; }
}
