using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace CloudTenant.UnitTests.Services;

public class UserServiceTests
{
    [Fact]
    public async Task GetUsersByTenant_WithNullTenantContext_LeaksData_Bug()
    {
        // This test demonstrates BUG #1: Cross-tenant data leak
        // When tenant context is null, the query may return unexpected results

        // Arrange
        var unitOfWorkMock = new Mock<IUnitOfWork>();
        var tenantContextMock = new Mock<ITenantContext>();
        var cacheServiceMock = new Mock<ICacheService>();
        var eventBusMock = new Mock<IEventBus>();
        var auditServiceMock = new Mock<IAuditService>();

        // Simulate lost tenant context
        tenantContextMock.Setup(c => c.TenantId).Returns((Guid?)null);

        var userRepoMock = new Mock<IUserRepository>();
        // BUG: When called with Guid.Empty, returns empty list instead of throwing
        userRepoMock.Setup(r => r.GetByTenantIdAsync(Guid.Empty, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<User>());

        unitOfWorkMock.Setup(u => u.Users).Returns(userRepoMock.Object);

        var userService = new UserService(
            unitOfWorkMock.Object,
            tenantContextMock.Object,
            cacheServiceMock.Object,
            eventBusMock.Object,
            auditServiceMock.Object);

        // Act
        var users = await userService.GetUsersByTenantAsync();

        // Assert
        // BUG #1: Instead of throwing an error when tenant context is null,
        // the service silently returns empty list or wrong data
        users.Should().BeEmpty("but in a buggy scenario might return cross-tenant data");
    }

    [Fact]
    public async Task CreateUser_ExceedsLimit_RaceCondition_Bug()
    {
        // This test demonstrates BUG #7: Missing limit enforcement
        // Race condition allows exceeding user limit

        // Arrange
        var tenantId = Guid.NewGuid();
        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Test",
            MaxUsers = 3,
            CurrentUserCount = 3 // Already at limit
        };

        var unitOfWorkMock = new Mock<IUnitOfWork>();
        var tenantContextMock = new Mock<ITenantContext>();
        var cacheServiceMock = new Mock<ICacheService>();
        var eventBusMock = new Mock<IEventBus>();
        var auditServiceMock = new Mock<IAuditService>();

        tenantContextMock.Setup(c => c.TenantId).Returns(tenantId);

        var tenantRepoMock = new Mock<ITenantRepository>();
        tenantRepoMock.Setup(r => r.GetByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(tenant);

        var userRepoMock = new Mock<IUserRepository>();
        userRepoMock.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        unitOfWorkMock.Setup(u => u.Tenants).Returns(tenantRepoMock.Object);
        unitOfWorkMock.Setup(u => u.Users).Returns(userRepoMock.Object);

        var userService = new UserService(
            unitOfWorkMock.Object,
            tenantContextMock.Object,
            cacheServiceMock.Object,
            eventBusMock.Object,
            auditServiceMock.Object);

        var request = new CreateUserRequest
        {
            Email = "new@test.com",
            Password = "pass",
            FirstName = "New",
            LastName = "User"
        };

        // Act & Assert
        // BUG #7: The check is done but not atomic - concurrent requests
        // could both pass the check before either increments the counter
        await Assert.ThrowsAsync<Domain.Exceptions.TenantLimitExceededException>(
            () => userService.CreateUserAsync(request));
    }
}
