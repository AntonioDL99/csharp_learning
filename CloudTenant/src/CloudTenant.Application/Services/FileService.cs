using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Exceptions;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Application.Services;

public interface IFileService
{
    Task<ProjectFile> UploadFileAsync(Guid projectId, string fileName, Stream content, Guid uploadedById, CancellationToken cancellationToken = default);
    Task<Stream?> DownloadFileAsync(Guid fileId, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(Guid fileId, CancellationToken cancellationToken = default);
}

public class FileService : IFileService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly IFileStorageService _storageService;
    private readonly IAuditService _auditService;

    public FileService(
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext,
        IFileStorageService storageService,
        IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
        _storageService = storageService;
        _auditService = auditService;
    }

    // BUG #16: File storage quota bypass - check happens before upload completes
    public async Task<ProjectFile> UploadFileAsync(Guid projectId, string fileName, Stream content, Guid uploadedById, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        var project = await _unitOfWork.Projects.GetByIdAsync(projectId, cancellationToken)
            ?? throw new ProjectNotFoundException(projectId);

        // Get file size
        var fileSize = content.Length;

        // BUG #16: Check quota BEFORE upload, but actual storage might change during upload
        // Also doesn't account for concurrent uploads
        if (tenant.CurrentStorageUsed + fileSize > tenant.MaxStorageBytes)
        {
            throw new TenantLimitExceededException("storage", (int)(tenant.MaxStorageBytes / 1024 / 1024));
        }

        // Upload file (this takes time, during which other uploads can exceed quota)
        var storagePath = await _storageService.UploadAsync(tenantId, fileName, content, cancellationToken);

        // BUG #15: Large payload handling - no size limit validation
        // A very large file could cause memory issues

        var file = new ProjectFile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProjectId = projectId,
            FileName = fileName,
            ContentType = GetContentType(fileName),
            FileSize = fileSize,
            StoragePath = storagePath,
            UploadedById = uploadedById,
            CreatedAt = DateTime.UtcNow
        };

        // Update tenant storage usage (non-atomic)
        tenant.CurrentStorageUsed += fileSize;
        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("FileUploaded", "ProjectFile", file.Id, null, file, cancellationToken);

        return file;
    }

    public async Task<Stream?> DownloadFileAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        // Simplified - in real implementation, fetch file metadata from database
        // BUG #22: No tenant isolation check on file access
        await Task.CompletedTask;
        return null;
    }

    public async Task DeleteFileAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        // Simplified implementation
        await _auditService.LogAsync("FileDeleted", "ProjectFile", fileId, null, null, cancellationToken);
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".json" => "application/json",
            ".xml" => "application/xml",
            _ => "application/octet-stream"
        };
    }
}
