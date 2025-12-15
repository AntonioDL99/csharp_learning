namespace CloudTenant.Application.DTOs;

public record TenantDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Subdomain { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string Plan { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? ActivatedAt { get; init; }
    public int CurrentUserCount { get; init; }
    public int MaxUsers { get; init; }
    public int CurrentProjectCount { get; init; }
    public int MaxProjects { get; init; }
    public long CurrentStorageUsed { get; init; }
    public long MaxStorageBytes { get; init; }
}

public record CreateTenantRequest
{
    public string Name { get; init; } = string.Empty;
    public string Subdomain { get; init; } = string.Empty;
    public string Plan { get; init; } = "Free";
    public string AdminEmail { get; init; } = string.Empty;
    public string AdminPassword { get; init; } = string.Empty;
}

public record UpdateTenantRequest
{
    public string? Name { get; init; }
    public string? Plan { get; init; }
    public int? MaxUsers { get; init; }
    public int? MaxProjects { get; init; }
    public long? MaxStorageBytes { get; init; }
}
