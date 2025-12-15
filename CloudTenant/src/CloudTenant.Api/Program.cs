using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using CloudTenant.Domain.Interfaces;
using CloudTenant.Infrastructure.Caching;
using CloudTenant.Infrastructure.Data;
using CloudTenant.Infrastructure.Repositories;
using CloudTenant.Infrastructure.Services;
using CloudTenant.Api.Middleware;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=cloudtenant.db"));

// Memory Cache
builder.Services.AddMemoryCache();

// BUG #9: Scoped DbContext injected into Singleton services
// TenantContext should be Scoped but is registered as Singleton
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
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IUsageService, UsageService>();
builder.Services.AddScoped<IFileService, FileService>();

// Infrastructure services
builder.Services.AddScoped<ICacheService, MemoryCacheService>();
builder.Services.AddSingleton<IEventBus, InMemoryEventBus>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddSingleton<IDistributedLockService, DistributedLockService>();
builder.Services.AddSingleton<IFileStorageService, FileStorageService>();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// BUG #23: Missing rate limiting middleware
// Should add rate limiting to prevent abuse

// Tenant resolution middleware
app.UseMiddleware<TenantResolutionMiddleware>();

// BUG #21: Authorization middleware missing or incorrectly ordered
app.UseAuthorization();

app.MapControllers();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.EnsureCreated();
}

app.Run();

// Make Program class accessible for integration tests
public partial class Program { }
