namespace CloudTenant.Application.Interfaces;

public interface ITenantContext
{
    Guid? TenantId { get; }
    string? TenantName { get; }
    void SetTenant(Guid tenantId, string tenantName);
    void Clear();
}

// BUG #4: Tenant context loss in async flow - using static instead of AsyncLocal
public class TenantContext : ITenantContext
{
    // BUG: Static fields lose context in async operations
    private static Guid? _tenantId;
    private static string? _tenantName;

    public Guid? TenantId => _tenantId;
    public string? TenantName => _tenantName;

    public void SetTenant(Guid tenantId, string tenantName)
    {
        _tenantId = tenantId;
        _tenantName = tenantName;
    }

    public void Clear()
    {
        _tenantId = null;
        _tenantName = null;
    }
}
