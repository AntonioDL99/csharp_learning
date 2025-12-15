namespace CloudTenant.Application.Interfaces;

public interface IFileStorageService
{
    Task<string> UploadAsync(Guid tenantId, string fileName, Stream content, CancellationToken cancellationToken = default);
    Task<Stream?> DownloadAsync(string storagePath, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default);
    Task<long> GetTenantStorageUsageAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
