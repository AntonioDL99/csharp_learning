using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Events;
using CloudTenant.Domain.Exceptions;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Application.Services;

public interface IUserService
{
    Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserDto>> GetUsersByTenantAsync(CancellationToken cancellationToken = default);
    Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public class UserService : IUserService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly ICacheService _cacheService;
    private readonly IEventBus _eventBus;
    private readonly IAuditService _auditService;

    public UserService(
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

    public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        // BUG #7: Missing limit enforcement - race condition allows exceeding limit
        // Check is done but not atomic with insert
        if (tenant.CurrentUserCount >= tenant.MaxUsers)
        {
            throw new TenantLimitExceededException("users", tenant.MaxUsers);
        }

        // Check email uniqueness within tenant
        var existingUser = await _unitOfWork.Users.GetByEmailAsync(request.Email, cancellationToken);
        if (existingUser != null && existingUser.TenantId == tenantId)
        {
            throw new DomainException("EMAIL_EXISTS", $"User with email '{request.Email}' already exists");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            Role = Enum.Parse<UserRole>(request.Role, ignoreCase: true),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Users.AddAsync(user, cancellationToken);

        // BUG #7: Non-atomic increment - another concurrent request could also increment
        tenant.CurrentUserCount++;
        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventBus.PublishAsync(new UserCreatedEvent(user.Id, tenantId, user.Email), cancellationToken);
        await _auditService.LogAsync("UserCreated", "User", user.Id, null, user, cancellationToken);

        return MapToDto(user);
    }

    public async Task<UserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);

        if (user == null) return null;

        // BUG #21: Broken access control - no tenant check
        // Should verify user belongs to current tenant

        return MapToDto(user);
    }

    // BUG #1: Cross-tenant data leak - query doesn't filter by tenant
    public async Task<IEnumerable<UserDto>> GetUsersByTenantAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId;

        // BUG: If tenantId is null (context lost), this returns ALL users across ALL tenants
        if (tenantId == null)
        {
            // Should throw, but instead falls through and may leak data
            var allUsers = await _unitOfWork.Users.GetByTenantIdAsync(Guid.Empty, cancellationToken);
            return allUsers.Select(MapToDto);
        }

        var users = await _unitOfWork.Users.GetByTenantIdAsync(tenantId.Value, cancellationToken);
        return users.Select(MapToDto);
    }

    public async Task<UserDto> UpdateUserAsync(Guid userId, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new UserNotFoundException(userId);

        // BUG #21: No tenant isolation check
        // Should verify: user.TenantId == _tenantContext.TenantId

        if (request.FirstName != null)
            user.FirstName = request.FirstName;

        if (request.LastName != null)
            user.LastName = request.LastName;

        if (request.Role != null)
            user.Role = Enum.Parse<UserRole>(request.Role, ignoreCase: true);

        if (request.IsActive.HasValue)
            user.IsActive = request.IsActive.Value;

        user.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("UserUpdated", "User", user.Id, null, user, cancellationToken);

        return MapToDto(user);
    }

    public async Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken)
            ?? throw new UserNotFoundException(userId);

        var tenantId = user.TenantId;

        await _unitOfWork.Users.DeleteAsync(userId, cancellationToken);

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken);
        if (tenant != null)
        {
            tenant.CurrentUserCount = Math.Max(0, tenant.CurrentUserCount - 1);
            await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync("UserDeleted", "User", userId, user, null, cancellationToken);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email.ToLowerInvariant(), cancellationToken);

        if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new DomainException("INVALID_CREDENTIALS", "Invalid email or password");
        }

        if (!user.IsActive)
        {
            throw new DomainException("USER_INACTIVE", "User account is inactive");
        }

        if (user.LockoutEndTime.HasValue && user.LockoutEndTime > DateTime.UtcNow)
        {
            throw new DomainException("USER_LOCKED", "User account is locked");
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.FailedLoginAttempts = 0;
        user.RefreshToken = GenerateRefreshToken();
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResponse
        {
            AccessToken = GenerateAccessToken(user),
            RefreshToken = user.RefreshToken,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            User = MapToDto(user)
        };
    }

    private static string HashPassword(string password)
    {
        return Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(password + "salt")));
    }

    private static bool VerifyPassword(string password, string hash)
    {
        return HashPassword(password) == hash;
    }

    private static string GenerateAccessToken(User user)
    {
        // Simplified - in production use JWT
        return Convert.ToBase64String(Guid.NewGuid().ToByteArray());
    }

    private static string GenerateRefreshToken()
    {
        return Convert.ToBase64String(Guid.NewGuid().ToByteArray());
    }

    private static UserDto MapToDto(User user) => new()
    {
        Id = user.Id,
        TenantId = user.TenantId,
        Email = user.Email,
        FirstName = user.FirstName,
        LastName = user.LastName,
        FullName = user.FullName,
        Role = user.Role.ToString(),
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };
}
