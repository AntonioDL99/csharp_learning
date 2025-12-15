using CloudTenant.Application.Interfaces;

namespace CloudTenant.Infrastructure.Services;

public class FileStorageService : IFileStorageService
{
    private readonly string _basePath;
    private readonly ITenantContext _tenantContext;

    // BUG #15: Large payload handling - no size limit
    private const long MaxFileSizeBytes = long.MaxValue; // BUG: Should have a reasonable limit

    public FileStorageService(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
        _basePath = Path.Combine(Directory.GetCurrentDirectory(), "storage");
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> UploadAsync(Guid tenantId, string fileName, Stream content, CancellationToken cancellationToken = default)
    {
        // BUG #15: No file size validation
        // Very large files could cause memory/disk issues

        var tenantPath = Path.Combine(_basePath, tenantId.ToString());
        Directory.CreateDirectory(tenantPath);

        var uniqueFileName = $"{Guid.NewGuid()}_{SanitizeFileName(fileName)}";
        var fullPath = Path.Combine(tenantPath, uniqueFileName);

        // BUG #16: File storage quota bypass
        // Quota check happens in the service layer, but actual file write happens here
        // Concurrent uploads can exceed quota

        await using var fileStream = new FileStream(fullPath, FileMode.Create);
        await content.CopyToAsync(fileStream, cancellationToken);

        return fullPath;
    }

    public async Task<Stream?> DownloadAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(storagePath))
        {
            return null;
        }

        // BUG #22: No tenant validation on file path
        // A user could potentially access files from other tenants by manipulating the path
        // Should verify storagePath is within tenant's directory

        var memoryStream = new MemoryStream();
        await using var fileStream = new FileStream(storagePath, FileMode.Open, FileAccess.Read);
        await fileStream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;
        return memoryStream;
    }

    public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
    {
        if (File.Exists(storagePath))
        {
            File.Delete(storagePath);
        }

        return Task.CompletedTask;
    }

    public Task<long> GetTenantStorageUsageAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenantPath = Path.Combine(_basePath, tenantId.ToString());

        if (!Directory.Exists(tenantPath))
        {
            return Task.FromResult(0L);
        }

        var totalSize = Directory.GetFiles(tenantPath, "*", SearchOption.AllDirectories)
            .Sum(f => new FileInfo(f).Length);

        return Task.FromResult(totalSize);
    }

    private static string SanitizeFileName(string fileName)
    {
        // BUG #17: Incomplete sanitization
        // Should also handle path traversal attempts like ../../../
        var invalidChars = Path.GetInvalidFileNameChars();
        return string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
    }
}
