namespace CloudTenant.Domain.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public class TenantNotFoundException : DomainException
{
    public TenantNotFoundException(Guid tenantId)
        : base("TENANT_NOT_FOUND", $"Tenant with ID {tenantId} was not found")
    {
    }
}

public class TenantLimitExceededException : DomainException
{
    public TenantLimitExceededException(string resource, int limit)
        : base("TENANT_LIMIT_EXCEEDED", $"Tenant has exceeded the {resource} limit of {limit}")
    {
    }
}

public class UserNotFoundException : DomainException
{
    public UserNotFoundException(Guid userId)
        : base("USER_NOT_FOUND", $"User with ID {userId} was not found")
    {
    }
}

public class ProjectNotFoundException : DomainException
{
    public ProjectNotFoundException(Guid projectId)
        : base("PROJECT_NOT_FOUND", $"Project with ID {projectId} was not found")
    {
    }
}

public class UnauthorizedTenantAccessException : DomainException
{
    public UnauthorizedTenantAccessException(Guid tenantId)
        : base("UNAUTHORIZED_TENANT_ACCESS", $"Access to tenant {tenantId} is not authorized")
    {
    }
}

public class ConcurrencyException : DomainException
{
    public ConcurrencyException(string entityType, Guid entityId)
        : base("CONCURRENCY_CONFLICT", $"A concurrency conflict occurred for {entityType} with ID {entityId}")
    {
    }
}
