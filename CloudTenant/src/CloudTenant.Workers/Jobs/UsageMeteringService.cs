using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Interfaces;
using CloudTenant.Domain.Events;

namespace CloudTenant.Workers.Jobs;

public class UsageMeteringService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IEventBus _eventBus;
    private readonly ILogger<UsageMeteringService> _logger;

    // BUG #10: Event handler reference held without cleanup
    private Func<UsageRecordedEvent, Task>? _usageHandler;

    public UsageMeteringService(
        IServiceProvider serviceProvider,
        IEventBus eventBus,
        ILogger<UsageMeteringService> logger)
    {
        _serviceProvider = serviceProvider;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Usage Metering Service starting");

        // BUG #10: Memory leak - event handler subscribed but never unsubscribed
        _usageHandler = HandleUsageRecorded;
        _eventBus.Subscribe(_usageHandler);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await AggregateUsageAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in usage metering service");
            }
        }

        // BUG #10: Unsubscribe never called if service crashes
    }

    private async Task HandleUsageRecorded(UsageRecordedEvent @event)
    {
        _logger.LogDebug("Usage recorded for tenant {TenantId}: {UsageType} = {Quantity}",
            @event.TenantId, @event.UsageType, @event.Quantity);

        // BUG #11: Event processing out-of-order
        // Events might be processed in different order than they occurred
        await Task.Delay(10); // Simulate processing time
    }

    private async Task AggregateUsageAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var tenantRepository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var tenants = await tenantRepository.GetAllAsync(cancellationToken);

        // BUG #2: Background job iterates all tenants without proper isolation
        foreach (var tenant in tenants)
        {
            try
            {
                // BUG #4: Setting tenant context in loop - race condition with async
                tenantContext.SetTenant(tenant.Id, tenant.Name);

                await AggregateForTenantAsync(tenant.Id, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error aggregating usage for tenant {TenantId}", tenant.Id);
            }
        }
    }

    private async Task AggregateForTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        // Simulated aggregation logic
        _logger.LogDebug("Aggregating usage for tenant {TenantId}", tenantId);
        await Task.Delay(100, cancellationToken);
    }

    public override void Dispose()
    {
        // BUG #10: Should unsubscribe from event bus
        // _eventBus.Unsubscribe(_usageHandler);
        base.Dispose();
    }
}
