using CloudTenant.Application.Interfaces;
using System.Collections.Concurrent;

namespace CloudTenant.Infrastructure.Services;

public class DistributedLockService : IDistributedLockService
{
    // BUG #11: Distributed lock failure - using in-memory locks (not truly distributed)
    private static readonly ConcurrentDictionary<string, LockInfo> _locks = new();

    public async Task<IAsyncDisposable?> TryAcquireLockAsync(string resource, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var deadline = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < deadline)
        {
            var lockInfo = new LockInfo
            {
                Resource = resource,
                AcquiredAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5)
            };

            // BUG #11: Race condition in lock acquisition
            // TryAdd is atomic but the entire check-and-add operation isn't safe
            if (_locks.TryAdd(resource, lockInfo))
            {
                return new AsyncLock(resource, ReleaseLock);
            }

            // Check if existing lock is expired
            if (_locks.TryGetValue(resource, out var existingLock) && existingLock.ExpiresAt < DateTime.UtcNow)
            {
                // BUG: Race condition - another thread might have already removed/replaced it
                _locks.TryRemove(resource, out _);
                continue;
            }

            await Task.Delay(100, cancellationToken);
        }

        return null;
    }

    public Task<bool> IsLockedAsync(string resource, CancellationToken cancellationToken = default)
    {
        if (_locks.TryGetValue(resource, out var lockInfo))
        {
            // Check expiration
            if (lockInfo.ExpiresAt > DateTime.UtcNow)
            {
                return Task.FromResult(true);
            }

            // Expired lock - clean up
            _locks.TryRemove(resource, out _);
        }

        return Task.FromResult(false);
    }

    private void ReleaseLock(string resource)
    {
        _locks.TryRemove(resource, out _);
    }

    private class LockInfo
    {
        public string Resource { get; set; } = string.Empty;
        public DateTime AcquiredAt { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    private class AsyncLock : IAsyncDisposable
    {
        private readonly string _resource;
        private readonly Action<string> _releaseAction;
        private bool _disposed;

        public AsyncLock(string resource, Action<string> releaseAction)
        {
            _resource = resource;
            _releaseAction = releaseAction;
        }

        public ValueTask DisposeAsync()
        {
            if (!_disposed)
            {
                _disposed = true;
                _releaseAction(_resource);
            }

            return ValueTask.CompletedTask;
        }
    }
}
