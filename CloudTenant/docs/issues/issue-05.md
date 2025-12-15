# Issue #5: Race Condition on Usage Metering

## Categoria
`Subscription/Billing` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
40-50 minuti

## Descrizione del Problema
Il sistema di metering dell'utilizzo sta riportando conteggi inferiori al reale. Alcuni record di utilizzo sembrano "persi" durante periodi di alto traffico API.

## Passaggi per Riprodurre
1. Simulare 100 chiamate API concorrenti che registrano utilizzo
2. Ogni chiamata dovrebbe incrementare il contatore di 1
3. Verificare che il totale finale sia 100
4. Il totale è spesso inferiore (es. 87, 92, etc.)

## Comportamento Atteso
Ogni chiamata a `RecordUsageAsync` dovrebbe atomicamente incrementare il contatore di utilizzo.

## Comportamento Attuale
Il pattern read-modify-write nel `UsageService` non è atomico, causando lost updates.

## File Coinvolti
- `src/CloudTenant.Application/Services/UsageService.cs`
- `src/CloudTenant.Domain/Entities/UsageRecord.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Il bug è nel pattern "leggi il valore corrente, calcola il nuovo, salva". Cosa succede se due thread leggono lo stesso valore?
</details>

<details>
<summary>Hint 2</summary>
Cerca il `Task.Delay(10)` in `RecordUsageAsync`. Questo simula una finestra di race condition. Usa lock distribuiti o operazioni atomiche.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UsageService.cs - RecordUsageAsync
public async Task RecordUsageAsync(RecordUsageRequest request, CancellationToken cancellationToken = default)
{
    var tenantId = _tenantContext.TenantId
        ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

    // Usa un lock distribuito per serializzare gli update
    var lockService = // inject IDistributedLockService
    var lockKey = $"usage:{tenantId}:{request.UsageType}";

    await using var lockHandle = await lockService.TryAcquireLockAsync(lockKey, TimeSpan.FromSeconds(5), cancellationToken);
    if (lockHandle == null)
    {
        throw new Exception("Could not acquire lock for usage metering");
    }

    // Ora il read-modify-write è serializzato
    var currentTotal = await GetCurrentUsageTotalAsync(tenantId, usageType, cancellationToken);
    usageRecord.RunningTotal = currentTotal + request.Quantity;

    // Oppure usa un'operazione atomica a livello database:
    // UPDATE UsageRecords SET RunningTotal = RunningTotal + @quantity WHERE ...
}
```

</details>

## Concetti di Apprendimento
- Race conditions e lost updates
- Optimistic vs pessimistic concurrency
- Distributed locking
- Atomic database operations

## Risorse Utili
- [Handling concurrency conflicts](https://docs.microsoft.com/en-us/ef/core/saving/concurrency)
- [Distributed locks with Redis](https://redis.io/topics/distlock)
