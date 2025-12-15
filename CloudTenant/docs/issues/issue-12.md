# Issue #12: Unbounded Queue Growth / Idempotency Key Collision

## Categoria
`Resource Management` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
Dopo periodi di alto carico, il servizio di billing diventa non responsivo. L'analisi mostra che la coda `_pendingInvoices` contiene milioni di elementi.

## Passaggi per Riprodurre
1. Disabilitare temporaneamente il processing della coda
2. Continuare ad aggiungere elementi con `QueueInvoice`
3. La coda cresce senza limiti fino all'esaurimento della memoria

## Comportamento Atteso
La coda dovrebbe avere un limite massimo e rifiutare nuovi elementi quando piena.

## Comportamento Attuale
`BillingBackgroundService._pendingInvoices` è una `Queue<Guid>` senza limiti.

## File Coinvolti
- `src/CloudTenant.Workers/Jobs/BillingBackgroundService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `_pendingInvoices` in `BillingBackgroundService`. C'è un check sulla dimensione prima di aggiungere?
</details>

<details>
<summary>Hint 2</summary>
Usa `Channel<T>` con `BoundedChannelOptions` per una coda con capacità limitata e backpressure.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// BillingBackgroundService.cs
public class BillingBackgroundService : BackgroundService
{
    private const int MaxQueueSize = 10000;
    private readonly Channel<Guid> _pendingInvoices;

    public BillingBackgroundService(IServiceProvider serviceProvider, ILogger<BillingBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;

        // Coda con limite
        _pendingInvoices = Channel.CreateBounded<Guid>(
            new BoundedChannelOptions(MaxQueueSize)
            {
                FullMode = BoundedChannelFullMode.Wait // o DropOldest
            });
    }

    public async Task QueueInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        // Ritorna false se la coda è piena (con FullMode.DropNewest)
        // Oppure aspetta se FullMode.Wait
        await _pendingInvoices.Writer.WriteAsync(invoiceId, cancellationToken);
    }

    private async Task ProcessPendingInvoicesAsync(CancellationToken cancellationToken)
    {
        await foreach (var invoiceId in _pendingInvoices.Reader.ReadAllAsync(cancellationToken))
        {
            // Process invoice...
        }
    }
}
```

</details>

## Concetti di Apprendimento
- Bounded queues e backpressure
- Channel<T> in .NET
- Resource limits e circuit breakers
- Queue overflow handling

## Risorse Utili
- [System.Threading.Channels](https://docs.microsoft.com/en-us/dotnet/core/extensions/channels)
- [Backpressure patterns](https://docs.microsoft.com/en-us/azure/architecture/patterns/throttling)
