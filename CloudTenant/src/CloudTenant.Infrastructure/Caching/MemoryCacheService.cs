using CloudTenant.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace CloudTenant.Infrastructure.Caching;

public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;
    private readonly ITenantContext _tenantContext;

    public MemoryCacheService(IMemoryCache cache, ITenantContext tenantContext)
    {
        _cache = cache;
        _tenantContext = tenantContext;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        // BUG #3: Cache key collision - no tenant prefix in key
        // Different tenants can access each other's cached data
        var cacheKey = key; // BUG: Should be $"{_tenantContext.TenantId}:{key}"

        _cache.TryGetValue(cacheKey, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        // BUG #3: Same issue - no tenant isolation
        var cacheKey = key;

        var options = new MemoryCacheEntryOptions();
        if (expiration.HasValue)
        {
            options.AbsoluteExpirationRelativeToNow = expiration;
        }
        else
        {
            options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
        }

        _cache.Set(cacheKey, value, options);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var cacheKey = key;
        _cache.Remove(cacheKey);
        return Task.CompletedTask;
    }

    public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        var existing = await GetAsync<T>(key, cancellationToken);
        if (existing != null)
        {
            return existing;
        }

        var value = await factory();
        await SetAsync(key, value, expiration, cancellationToken);
        return value;
    }
}
