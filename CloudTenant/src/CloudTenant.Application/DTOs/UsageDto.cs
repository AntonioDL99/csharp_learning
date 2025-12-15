namespace CloudTenant.Application.DTOs;

public record UsageDto
{
    public Guid TenantId { get; init; }
    public string UsageType { get; init; } = string.Empty;
    public long TotalQuantity { get; init; }
    public DateTime PeriodStart { get; init; }
    public DateTime PeriodEnd { get; init; }
    public List<UsageDetailDto> Details { get; init; } = new();
}

public record UsageDetailDto
{
    public DateTime RecordedAt { get; init; }
    public long Quantity { get; init; }
    public string? Metadata { get; init; }
}

public record RecordUsageRequest
{
    public string UsageType { get; init; } = string.Empty;
    public long Quantity { get; init; }
    public string? Metadata { get; init; }
}

public record UsageSummaryDto
{
    public Guid TenantId { get; init; }
    public int TotalUsers { get; init; }
    public int TotalProjects { get; init; }
    public long TotalStorageBytes { get; init; }
    public long TotalApiCalls { get; init; }
    public decimal EstimatedCost { get; init; }
}
