using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Events;
using CloudTenant.Domain.Exceptions;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Application.Services;

public interface IProjectService
{
    Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, Guid userId, CancellationToken cancellationToken = default);
    Task<ProjectDto?> GetProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProjectDto>> GetProjectsAsync(CancellationToken cancellationToken = default);
    Task<ProjectDto> UpdateProjectAsync(Guid projectId, UpdateProjectRequest request, CancellationToken cancellationToken = default);
    Task DeleteProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}

public class ProjectService : IProjectService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly ICacheService _cacheService;
    private readonly IEventBus _eventBus;
    private readonly IAuditService _auditService;

    public ProjectService(
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext,
        ICacheService cacheService,
        IEventBus eventBus,
        IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
        _cacheService = cacheService;
        _eventBus = eventBus;
        _auditService = auditService;
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, Guid userId, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        // BUG #7: Limit check without atomic operation
        if (tenant.CurrentProjectCount >= tenant.MaxProjects)
        {
            throw new TenantLimitExceededException("projects", tenant.MaxProjects);
        }

        var project = new Project
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description,
            Status = ProjectStatus.Draft,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            OwnerId = userId,
            Version = 1,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Projects.AddAsync(project, cancellationToken);

        // BUG #7: Non-atomic increment
        tenant.CurrentProjectCount++;
        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventBus.PublishAsync(new ProjectCreatedEvent(project.Id, tenantId, project.Name), cancellationToken);
        await _auditService.LogAsync("ProjectCreated", "Project", project.Id, null, project, cancellationToken);

        return await GetProjectDtoAsync(project, cancellationToken);
    }

    public async Task<ProjectDto?> GetProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _unitOfWork.Projects.GetByIdWithTasksAsync(projectId, cancellationToken);

        if (project == null) return null;

        // BUG #22: Insecure direct object reference - no tenant check
        // Should verify: project.TenantId == _tenantContext.TenantId

        return await GetProjectDtoAsync(project, cancellationToken);
    }

    public async Task<IEnumerable<ProjectDto>> GetProjectsAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        var projects = await _unitOfWork.Projects.GetByTenantIdAsync(tenantId, cancellationToken);

        var result = new List<ProjectDto>();
        foreach (var project in projects)
        {
            result.Add(await GetProjectDtoAsync(project, cancellationToken));
        }

        return result;
    }

    // BUG #10: Optimistic concurrency bypass - version not properly checked
    public async Task<ProjectDto> UpdateProjectAsync(Guid projectId, UpdateProjectRequest request, CancellationToken cancellationToken = default)
    {
        var project = await _unitOfWork.Projects.GetByIdAsync(projectId, cancellationToken)
            ?? throw new ProjectNotFoundException(projectId);

        // BUG: Version check exists but is ineffective - no database-level enforcement
        if (request.Version.HasValue && request.Version.Value != project.Version)
        {
            throw new ConcurrencyException("Project", projectId);
        }

        if (request.Name != null)
            project.Name = request.Name;

        if (request.Description != null)
            project.Description = request.Description;

        if (request.Status != null)
            project.Status = Enum.Parse<ProjectStatus>(request.Status, ignoreCase: true);

        if (request.StartDate.HasValue)
            project.StartDate = request.StartDate;

        if (request.EndDate.HasValue)
            project.EndDate = request.EndDate;

        project.Version++;
        project.UpdatedAt = DateTime.UtcNow;

        // BUG: No actual optimistic concurrency in database - can overwrite other changes
        await _unitOfWork.Projects.UpdateAsync(project, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("ProjectUpdated", "Project", project.Id, null, project, cancellationToken);

        return await GetProjectDtoAsync(project, cancellationToken);
    }

    public async Task DeleteProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _unitOfWork.Projects.GetByIdAsync(projectId, cancellationToken)
            ?? throw new ProjectNotFoundException(projectId);

        var tenantId = project.TenantId;

        await _unitOfWork.Projects.DeleteAsync(projectId, cancellationToken);

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken);
        if (tenant != null)
        {
            tenant.CurrentProjectCount = Math.Max(0, tenant.CurrentProjectCount - 1);
            await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("ProjectDeleted", "Project", projectId, project, null, cancellationToken);
    }

    private async Task<ProjectDto> GetProjectDtoAsync(Project project, CancellationToken cancellationToken)
    {
        var owner = await _unitOfWork.Users.GetByIdAsync(project.OwnerId, cancellationToken);
        var tasks = await _unitOfWork.Tasks.GetByProjectIdAsync(project.Id, cancellationToken);
        var taskList = tasks.ToList();

        return new ProjectDto
        {
            Id = project.Id,
            TenantId = project.TenantId,
            Name = project.Name,
            Description = project.Description,
            Status = project.Status.ToString(),
            StartDate = project.StartDate,
            EndDate = project.EndDate,
            OwnerId = project.OwnerId,
            OwnerName = owner?.FullName ?? "Unknown",
            TaskCount = taskList.Count,
            CompletedTaskCount = taskList.Count(t => t.Status == Domain.Entities.TaskStatus.Done),
            CreatedAt = project.CreatedAt
        };
    }
}
