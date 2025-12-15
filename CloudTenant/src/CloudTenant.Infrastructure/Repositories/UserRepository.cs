using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Interfaces;
using CloudTenant.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CloudTenant.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ITenantContext _tenantContext;

    public UserRepository(ApplicationDbContext context, ITenantContext tenantContext)
    {
        _context = context;
        _tenantContext = tenantContext;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Users.FindAsync(new object[] { id }, cancellationToken);
    }

    // BUG #1: Cross-tenant data leak - email lookup without tenant filter
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        // BUG: Should filter by tenant, but doesn't
        // This can return users from OTHER tenants if email matches
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant(), cancellationToken);
    }

    public async Task<IEnumerable<User>> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        // BUG #2: Missing tenant filter in background job context
        // If tenantId is Guid.Empty, this will return no users but should throw
        if (tenantId == Guid.Empty)
        {
            // BUG: Returns empty list instead of throwing - masks the problem
            return Enumerable.Empty<User>();
        }

        return await _context.Users
            .Where(u => u.TenantId == tenantId)
            .ToListAsync(cancellationToken);
    }

    public async Task<User> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
        return user;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _context.Users.Update(user);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await GetByIdAsync(id, cancellationToken);
        if (user != null)
        {
            _context.Users.Remove(user);
        }
    }

    public async Task<int> GetUserCountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Users.CountAsync(u => u.TenantId == tenantId, cancellationToken);
    }
}
