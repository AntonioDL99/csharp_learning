using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace CloudTenant.UnitTests.Services;

public class TenantServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICacheService> _cacheServiceMock;
    private readonly Mock<IEventBus> _eventBusMock;
    private readonly Mock<IAuditService> _auditServiceMock;
    private readonly TenantService _tenantService;

    public TenantServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _cacheServiceMock = new Mock<ICacheService>();
        _eventBusMock = new Mock<IEventBus>();
        _auditServiceMock = new Mock<IAuditService>();

        _tenantService = new TenantService(
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object,
            _eventBusMock.Object,
            _auditServiceMock.Object);
    }

    [Fact]
    public async Task CreateTenant_ShouldCreateTenantAndAdminUser()
    {
        // Arrange
        var request = new CreateTenantRequest
        {
            Name = "Test Company",
            Subdomain = "testcompany",
            Plan = "Starter",
            AdminEmail = "admin@testcompany.com",
            AdminPassword = "Password123!"
        };

        var tenantRepoMock = new Mock<ITenantRepository>();
        tenantRepoMock.Setup(r => r.SubdomainExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        tenantRepoMock.Setup(r => r.AddAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tenant t, CancellationToken _) => t);

        var userRepoMock = new Mock<IUserRepository>();
        userRepoMock.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User u, CancellationToken _) => u);

        _unitOfWorkMock.Setup(u => u.Tenants).Returns(tenantRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Users).Returns(userRepoMock.Object);

        // Act
        var result = await _tenantService.CreateTenantAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Test Company");
        result.Subdomain.Should().Be("testcompany");
        result.Plan.Should().Be("Starter");
    }

    [Fact]
    public async Task UpdateTenant_DoesNotInvalidateCache_Bug()
    {
        // This test demonstrates BUG #3: Cache not invalidated after update
        // Arrange
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Original Name",
            Subdomain = "test",
            Status = TenantStatus.Active,
            Plan = SubscriptionPlan.Starter
        };

        var tenantRepoMock = new Mock<ITenantRepository>();
        tenantRepoMock.Setup(r => r.GetByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        _unitOfWorkMock.Setup(u => u.Tenants).Returns(tenantRepoMock.Object);

        var request = new UpdateTenantRequest { Name = "Updated Name" };

        // Act
        await _tenantService.UpdateTenantAsync(tenantId, request);

        // Assert - BUG: Cache.RemoveAsync was NEVER called
        _cacheServiceMock.Verify(
            c => c.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never, // This is the bug - should be Times.Once
            "Cache should be invalidated after update but it's not (BUG #3)");
    }
}
