using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Infrastructure.Data;
using System.Text.Json;

namespace CloudTenant.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public AuditService(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task LogAsync(string action, string entityType, Guid? entityId, object? oldValues, object? newValues, CancellationToken cancellationToken = default)
    {
        var auditLog = new AuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues) : null,
            NewValues = newValues != null ? JsonSerializer.Serialize(newValues) : null,
            Timestamp = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        // BUG #24: Audit log tampering - no integrity hash calculated
        // IntegrityHash should be computed to detect tampering
        auditLog.IntegrityHash = null; // BUG: Should calculate hash of log entry

        // BUG #19: Audit logging inconsistent - sometimes uses local time
        // Some places might call this with DateTime.Now instead of UtcNow

        await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<AuditLogEntry>> GetLogsAsync(Guid? tenantId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (tenantId.HasValue)
        {
            query = query.Where(l => l.TenantId == tenantId);
        }

        // BUG #20: Date/timezone bugs in filtering
        if (from.HasValue)
        {
            // BUG: If 'from' is in local time but Timestamp is UTC, filtering is wrong
            query = query.Where(l => l.Timestamp >= from.Value);
        }

        if (to.HasValue)
        {
            // BUG: Same issue with 'to' parameter
            query = query.Where(l => l.Timestamp <= to.Value);
        }

        var logs = await Task.FromResult(query.ToList());

        return logs.Select(l => new AuditLogEntry
        {
            Id = l.Id,
            TenantId = l.TenantId,
            UserId = l.UserId,
            Action = l.Action,
            EntityType = l.EntityType,
            EntityId = l.EntityId,
            OldValues = l.OldValues,
            NewValues = l.NewValues,
            Timestamp = l.Timestamp
        });
    }
}
