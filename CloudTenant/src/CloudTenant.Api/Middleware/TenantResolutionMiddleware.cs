using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Api.Middleware;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, ITenantRepository tenantRepository)
    {
        // Skip tenant resolution for certain paths
        if (ShouldSkipTenantResolution(context.Request.Path))
        {
            await _next(context);
            return;
        }

        // Try to resolve tenant from header
        var tenantId = ResolveTenantId(context);

        if (tenantId.HasValue)
        {
            var tenant = await tenantRepository.GetByIdAsync(tenantId.Value);
            if (tenant != null)
            {
                tenantContext.SetTenant(tenant.Id, tenant.Name);
                _logger.LogDebug("Resolved tenant: {TenantId} - {TenantName}", tenant.Id, tenant.Name);
            }
            else
            {
                _logger.LogWarning("Tenant not found: {TenantId}", tenantId);
            }
        }
        else
        {
            // BUG #4: Tenant context loss - if header missing, context is not set
            // but request continues, potentially accessing wrong tenant data
            _logger.LogDebug("No tenant ID in request");
        }

        try
        {
            await _next(context);
        }
        finally
        {
            // BUG #4: Clear is called but static field persists across requests
            tenantContext.Clear();
        }
    }

    private static bool ShouldSkipTenantResolution(PathString path)
    {
        var skipPaths = new[] { "/api/tenants", "/api/admin", "/health", "/swagger" };
        return skipPaths.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
    }

    private static Guid? ResolveTenantId(HttpContext context)
    {
        // Try header first
        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var headerValue) &&
            Guid.TryParse(headerValue, out var tenantId))
        {
            return tenantId;
        }

        // Try query string
        if (context.Request.Query.TryGetValue("tenantId", out var queryValue) &&
            Guid.TryParse(queryValue, out var queryTenantId))
        {
            return queryTenantId;
        }

        // Try subdomain
        var host = context.Request.Host.Host;
        var parts = host.Split('.');
        if (parts.Length > 2)
        {
            // Could look up tenant by subdomain, but for simplicity we use IDs
        }

        return null;
    }
}
