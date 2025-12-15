using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using CloudTenant.Domain.Interfaces;
using CloudTenant.Infrastructure.Caching;
using CloudTenant.Infrastructure.Data;
using CloudTenant.Infrastructure.Repositories;
using CloudTenant.Infrastructure.Services;
using CloudTenant.Workers.Jobs;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=cloudtenant.db"));

// Memory Cache
builder.Services.AddMemoryCache();

// BUG #2: TenantContext as Singleton in background service
// Background jobs don't have HttpContext, so tenant context is shared
builder.Services.AddSingleton<ITenantContext, TenantContext>();

// Repositories
builder.Services.AddScoped<ITenantRepository, TenantRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Services
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IUsageService, UsageService>();

// Infrastructure services
builder.Services.AddScoped<ICacheService, MemoryCacheService>();
builder.Services.AddSingleton<IEventBus, InMemoryEventBus>();
builder.Services.AddScoped<IAuditService, AuditService>();

// Background services
builder.Services.AddHostedService<BillingBackgroundService>();
builder.Services.AddHostedService<UsageMeteringService>();
builder.Services.AddHostedService<TenantCleanupService>();

var host = builder.Build();
host.Run();
