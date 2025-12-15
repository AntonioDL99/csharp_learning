# Issue #2: Missing Tenant Filter in Background Job

## Categoria
`Tenant Isolation` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
30-45 minuti

## Descrizione del Problema
Il team di operations ha notato che i background job per il metering dell'utilizzo stanno processando dati in modo anomalo. In alcuni casi, i dati di utilizzo sembrano essere attribuiti al tenant sbagliato.

## Passaggi per Riprodurre
1. Avviare il servizio Workers con più tenant attivi
2. Osservare i log del `UsageMeteringService`
3. Notare che il tenant context viene impostato ma poi perso durante l'iterazione async

## Comportamento Atteso
Ogni iterazione del background job dovrebbe operare in modo isolato per ogni tenant, con il contesto correttamente impostato per l'intera durata dell'operazione.

## Comportamento Attuale
Il repository restituisce una lista vuota invece di sollevare un'eccezione quando il TenantId è vuoto, mascherando il problema.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Repositories/UserRepository.cs`
- `src/CloudTenant.Workers/Jobs/UsageMeteringService.cs`
- `src/CloudTenant.Workers/Jobs/BillingBackgroundService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cosa succede quando `tenantId` è `Guid.Empty`? Il codice dovrebbe fallire, non silenziosamente restituire dati vuoti.
</details>

<details>
<summary>Hint 2</summary>
In `UserRepository.GetByTenantIdAsync`, cerca la condizione che gestisce `Guid.Empty`. Questa dovrebbe lanciare un'eccezione.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UserRepository.cs
public async Task<IEnumerable<User>> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
{
    if (tenantId == Guid.Empty)
    {
        throw new ArgumentException("TenantId cannot be empty", nameof(tenantId));
    }

    return await _context.Users
        .Where(u => u.TenantId == tenantId)
        .ToListAsync(cancellationToken);
}
```

</details>

## Concetti di Apprendimento
- Fail-fast principle
- Guard clauses
- Background job isolation
- Logging e osservabilità

## Risorse Utili
- [Defensive Programming](https://en.wikipedia.org/wiki/Defensive_programming)
- [Background tasks in ASP.NET Core](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services)
