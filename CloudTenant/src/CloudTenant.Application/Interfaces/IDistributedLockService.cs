namespace CloudTenant.Application.Interfaces;

public interface IDistributedLockService
{
    Task<IAsyncDisposable?> TryAcquireLockAsync(string resource, TimeSpan timeout, CancellationToken cancellationToken = default);
    Task<bool> IsLockedAsync(string resource, CancellationToken cancellationToken = default);
}

public interface IAsyncLock : IAsyncDisposable
{
    string Resource { get; }
    DateTime AcquiredAt { get; }
}
