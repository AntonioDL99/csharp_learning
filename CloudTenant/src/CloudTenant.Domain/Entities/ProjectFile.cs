namespace CloudTenant.Domain.Entities;

public class ProjectFile : TenantEntity
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Guid ProjectId { get; set; }
    public Guid UploadedById { get; set; }

    // Navigation
    public virtual Project? Project { get; set; }
    public virtual User? UploadedBy { get; set; }
}
