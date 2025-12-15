using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Workers.Jobs;

public class BillingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BillingBackgroundService> _logger;

    // BUG #10: Memory leak - timer not disposed
    private Timer? _timer;

    // BUG #12: Unbounded queue growth - no limit on queued work items
    private readonly Queue<Guid> _pendingInvoices = new();

    public BillingBackgroundService(IServiceProvider serviceProvider, ILogger<BillingBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Billing Background Service starting");

        // BUG #10: Timer created but not properly tracked for disposal
        _timer = new Timer(
            callback: _ => ProcessPendingInvoices(),
            state: null,
            dueTime: TimeSpan.Zero,
            period: TimeSpan.FromMinutes(5));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessMonthlyBillingAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in billing background service");
                // BUG #25: Error handling incomplete - continues silently
            }
        }
    }

    private async Task ProcessMonthlyBillingAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var tenantRepository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        var billingService = scope.ServiceProvider.GetRequiredService<IBillingService>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var tenants = await tenantRepository.GetAllAsync(cancellationToken);

        foreach (var tenant in tenants)
        {
            try
            {
                // BUG #2: Missing tenant filter - background job processes all tenants
                // but doesn't properly set tenant context for each iteration

                // BUG #4: Tenant context not properly set for async operations
                tenantContext.SetTenant(tenant.Id, tenant.Name);

                // Check if billing is due
                var today = DateTime.UtcNow;
                var billingDay = tenant.SubscriptionStartDate.Day;

                if (today.Day == billingDay)
                {
                    var periodEnd = today;
                    var periodStart = today.AddMonths(-1);

                    await billingService.GenerateInvoiceAsync(tenant.Id, periodStart, periodEnd, cancellationToken);
                    _logger.LogInformation("Generated invoice for tenant {TenantId}", tenant.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing billing for tenant {TenantId}", tenant.Id);
                // BUG: Continues to next tenant, but tenant context might be corrupted
            }
            finally
            {
                // BUG #4: Clear might affect other async operations in progress
                tenantContext.Clear();
            }
        }
    }

    // BUG #12: Unbounded queue - no limit check
    private void ProcessPendingInvoices()
    {
        while (_pendingInvoices.Count > 0)
        {
            var invoiceId = _pendingInvoices.Dequeue();
            // Process invoice...
            _logger.LogDebug("Processing pending invoice {InvoiceId}", invoiceId);
        }
    }

    public void QueueInvoice(Guid invoiceId)
    {
        // BUG #12: No limit on queue size - can grow unbounded
        _pendingInvoices.Enqueue(invoiceId);
    }

    public override void Dispose()
    {
        // BUG #10: Timer disposal is in Dispose but might be called after timer callback
        _timer?.Dispose();
        base.Dispose();
    }
}
