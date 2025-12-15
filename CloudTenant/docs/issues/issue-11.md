# Issue #11: Event Processing Out-of-Order / Distributed Lock Failure

## Categoria
`Concurrency` - P2 (Functionality)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
40-50 minuti

## Descrizione del Problema
Gli eventi di dominio vengono elaborati in ordine non deterministico. In alcuni casi, un evento "OrderCompleted" viene processato prima di "OrderCreated", causando inconsistenze nei dati.

## Passaggi per Riprodurre
1. Pubblicare rapidamente 10 eventi in sequenza
2. Osservare l'ordine di elaborazione nei log
3. L'ordine non corrisponde all'ordine di pubblicazione

## Comportamento Atteso
Gli eventi dovrebbero essere elaborati nell'ordine in cui sono stati pubblicati (FIFO).

## Comportamento Attuale
`InMemoryEventBus` usa una `ConcurrentQueue` ma il processing può avvenire in parallelo, perdendo l'ordine.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Services/InMemoryEventBus.cs`
- `src/CloudTenant.Infrastructure/Services/DistributedLockService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Il semaforo in `ProcessEventsAsync` usa `WaitAsync(0)` - cosa significa se un altro thread sta già processando?
</details>

<details>
<summary>Hint 2</summary>
Quando `WaitAsync(0)` fallisce, il metodo ritorna senza processare. Ma gli eventi nel queue potrebbero essere processati fuori ordine da thread diversi. Inoltre, `DistributedLockService` usa locks in-memory, non distribuiti.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// InMemoryEventBus.cs
public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
{
    var eventType = typeof(TEvent);

    // Elabora sincronamente per mantenere l'ordine
    await _processingLock.WaitAsync(cancellationToken);
    try
    {
        if (_handlers.TryGetValue(eventType, out var handlers))
        {
            foreach (var handler in handlers.ToList())
            {
                var task = (Task)handler.DynamicInvoke(@event)!;
                await task;
            }
        }
    }
    finally
    {
        _processingLock.Release();
    }
}

// DistributedLockService.cs - per un vero distributed lock
// Usare Redis, SQL Server, o altro storage distribuito
// L'implementazione in-memory funziona solo per single-instance
```

</details>

## Concetti di Apprendimento
- Event ordering e delivery guarantees
- Distributed locking patterns
- Message queue semantics
- Eventual consistency

## Risorse Utili
- [Message ordering](https://docs.particular.net/nservicebus/messaging/messages-events-commands#ordering)
- [Distributed Locks with Redis](https://redis.io/topics/distlock)
