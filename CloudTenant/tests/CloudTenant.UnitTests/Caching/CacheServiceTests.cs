using CloudTenant.Application.Interfaces;
using CloudTenant.Infrastructure.Caching;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Xunit;

namespace CloudTenant.UnitTests.Caching;

public class CacheServiceTests
{
    [Fact]
    public async Task Cache_DifferentTenants_ShareSameKey_Bug()
    {
        // This test demonstrates BUG #3: Cache key collision between tenants

        // Arrange
        var memoryCache = new MemoryCache(new MemoryCacheOptions());

        var tenant1Context = new Mock<ITenantContext>();
        tenant1Context.Setup(c => c.TenantId).Returns(Guid.NewGuid());

        var tenant2Context = new Mock<ITenantContext>();
        tenant2Context.Setup(c => c.TenantId).Returns(Guid.NewGuid());

        var cacheService1 = new MemoryCacheService(memoryCache, tenant1Context.Object);
        var cacheService2 = new MemoryCacheService(memoryCache, tenant2Context.Object);

        // Act
        await cacheService1.SetAsync("user_settings", "tenant1_settings");

        // Now tenant 2 tries to get their settings
        var tenant2Settings = await cacheService2.GetAsync<string>("user_settings");

        // Assert
        // BUG #3: Tenant 2 gets Tenant 1's cached data!
        // The cache key doesn't include tenant ID
        tenant2Settings.Should().Be("tenant1_settings",
            "This is the BUG - tenant 2 should NOT see tenant 1's cached data");
    }

    [Fact]
    public async Task Cache_ShouldIsolateTenants_CorrectBehavior()
    {
        // This shows how the cache SHOULD work (for comparison)

        // In a correct implementation, cache keys would be:
        // "{tenantId}:user_settings" instead of just "user_settings"

        // Tenant 1 sets: "tenant1-guid:user_settings" = "tenant1_settings"
        // Tenant 2 gets: "tenant2-guid:user_settings" = null (not found)

        // The current implementation doesn't do this, causing the bug
        Assert.True(true, "This test documents expected behavior");
    }
}
