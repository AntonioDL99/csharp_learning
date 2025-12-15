using CloudTenant.Domain.Interfaces;
using CloudTenant.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Storage;

namespace CloudTenant.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IDbContextTransaction? _transaction;

    private ITenantRepository? _tenants;
    private IUserRepository? _users;
    private IProjectRepository? _projects;
    private ITaskRepository? _tasks;

    public UnitOfWork(
        ApplicationDbContext context,
        ITenantRepository tenantRepository,
        IUserRepository userRepository,
        IProjectRepository projectRepository,
        ITaskRepository taskRepository)
    {
        _context = context;
        _tenants = tenantRepository;
        _users = userRepository;
        _projects = projectRepository;
        _tasks = taskRepository;
    }

    public ITenantRepository Tenants => _tenants!;
    public IUserRepository Users => _users!;
    public IProjectRepository Projects => _projects!;
    public ITaskRepository Tasks => _tasks!;

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            await _transaction.RollbackAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
