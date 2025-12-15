# Issue #10: Memory Leak - Event Handlers Never Unsubscribed

## Categoria
`Resource Management` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
Il servizio Worker, dopo lunghi periodi di esecuzione, mostra un utilizzo della memoria in costante crescita. L'analisi del heap dump mostra migliaia di delegate references non rilasciati.

## Passaggi per Riprodurre
1. Avviare `UsageMeteringService`
2. Pubblicare eventi per un periodo prolungato
3. Misurare il numero di handler registrati nell'`InMemoryEventBus`
4. Il numero cresce anche dopo che i servizi vengono disposti

## Comportamento Atteso
Quando un servizio viene disposto, i suoi event handlers dovrebbero essere rimossi (unsubscribe).

## Comportamento Attuale
`UsageMeteringService` fa `Subscribe` nel costruttore ma non fa mai `Unsubscribe` nel `Dispose`.

## File Coinvolti
- `src/CloudTenant.Workers/Jobs/UsageMeteringService.cs`
- `src/CloudTenant.Workers/Jobs/BillingBackgroundService.cs`
- `src/CloudTenant.Infrastructure/Services/InMemoryEventBus.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `Subscribe` nei file Workers. C'è un corrispondente `Unsubscribe`?
</details>

<details>
<summary>Hint 2</summary>
Nel `Dispose()` di `UsageMeteringService`, l'unsubscribe è commentato. Inoltre, `InMemoryEventBus` ha una lista statica `_globalHandlers` che non viene mai pulita.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UsageMeteringService.cs
public override void Dispose()
{
    // Unsubscribe dall'event bus
    if (_usageHandler != null)
    {
        _eventBus.Unsubscribe(_usageHandler);
        _usageHandler = null;
    }
    base.Dispose();
}

// InMemoryEventBus.cs - Rimuovere la lista statica
public class InMemoryEventBus : IEventBus
{
    private readonly ConcurrentDictionary<Type, List<Delegate>> _handlers = new();
    // Rimosso: private static readonly List<Delegate> _globalHandlers = new();

    public void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : DomainEvent
    {
        // Non aggiungere a _globalHandlers
        _handlers.AddOrUpdate(/* ... */);
    }
}

// BillingBackgroundService.cs
public override void Dispose()
{
    _timer?.Dispose();
    _timer = null;
    base.Dispose();
}
```

</details>

## Concetti di Apprendimento
- Event handler memory leaks
- IDisposable pattern
- Weak references
- Event-driven architecture cleanup

## Risorse Utili
- [Event handler memory leaks](https://michaelscodingspot.com/ways-to-cause-memory-leaks-in-dotnet/)
- [Weak Event Pattern](https://docs.microsoft.com/en-us/dotnet/desktop/wpf/advanced/weak-event-patterns)
