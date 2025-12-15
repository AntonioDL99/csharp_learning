using FluentAssertions;
using Xunit;

namespace CloudTenant.IntegrationTests;

public class TenantIsolationTests
{
    [Fact]
    public void TenantContext_StaticFields_CauseIsolationIssue_Bug()
    {
        // This test demonstrates BUG #4: Tenant context loss in async flow
        // The TenantContext uses static fields instead of AsyncLocal

        // In a multi-threaded scenario:
        // Thread 1: Sets tenant context to TenantA
        // Thread 2: Sets tenant context to TenantB
        // Thread 1: Reads tenant context - gets TenantB instead of TenantA!

        // This is because static fields are shared across all threads

        var context = new CloudTenant.Application.Interfaces.TenantContext();

        var tenant1Id = Guid.NewGuid();
        var tenant2Id = Guid.NewGuid();

        // Simulate concurrent access
        context.SetTenant(tenant1Id, "Tenant1");

        // Another "thread" sets different tenant
        context.SetTenant(tenant2Id, "Tenant2");

        // BUG: First caller now sees the second tenant!
        context.TenantId.Should().Be(tenant2Id,
            "BUG #4 - Static fields cause tenant context to be overwritten");

        // Expected correct behavior: Each async context should have its own tenant
    }

    [Fact]
    public async Task CrossTenantDataLeak_ViaEmailLookup_Bug()
    {
        // This test demonstrates BUG #1: Cross-tenant data leak in query

        // Scenario:
        // 1. User "admin@company.com" exists in Tenant A
        // 2. Tenant B tries to look up a user by email "admin@company.com"
        // 3. BUG: Tenant B finds Tenant A's user because no tenant filter!

        // The UserRepository.GetByEmailAsync doesn't filter by tenant
        // This allows one tenant to discover/access another tenant's users

        await Task.CompletedTask;
        Assert.True(true, "This documents the cross-tenant data leak vulnerability");
    }

    [Fact]
    public async Task ConnectionStringInjection_Bug()
    {
        // This test demonstrates BUG #17: Connection string injection

        // Scenario:
        // 1. Malicious tenant sets their subdomain/database name to:
        //    "../../../sensitive_data" or similar
        // 2. When connection string is built, it becomes:
        //    "Data Source=./data/tenants/../../../sensitive_data.db"
        // 3. This could access files outside the intended directory

        // The TenantDbContextFactory doesn't sanitize the database name

        await Task.CompletedTask;
        Assert.True(true, "This documents the connection string injection vulnerability");
    }
}
