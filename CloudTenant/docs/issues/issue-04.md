# Issue #4: Tenant Context Loss in Async Flow

## Categoria
`Tenant Isolation` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐⭐

## Tempo Stimato
60-90 minuti

## Descrizione del Problema
In scenari di alto carico, le operazioni async sembrano "mescolare" i contesti tenant. Un'operazione iniziata per TenantA a volte completa con il contesto di TenantB, causando scritture di dati nel tenant sbagliato.

## Passaggi per Riprodurre
1. Simulare richieste concorrenti da due tenant diversi
2. Ogni richiesta esegue un'operazione async lunga (es. generazione fattura)
3. Osservare che il tenant context può cambiare durante l'esecuzione

## Comportamento Atteso
Il tenant context dovrebbe essere isolato per ogni flow async usando `AsyncLocal<T>`.

## Comportamento Attuale
`TenantContext` usa campi statici (`private static Guid?`), che sono condivisi tra tutti i thread.

## File Coinvolti
- `src/CloudTenant.Application/Interfaces/ITenantContext.cs`
- `src/CloudTenant.Api/Middleware/TenantResolutionMiddleware.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca la keyword `static` nella classe `TenantContext`. I campi statici sono condivisi tra thread.
</details>

<details>
<summary>Hint 2</summary>
.NET fornisce `AsyncLocal<T>` per mantenere valori specifici per il flow async corrente. Sostituisci i campi static con AsyncLocal.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// ITenantContext.cs
public class TenantContext : ITenantContext
{
    // Corretto: AsyncLocal mantiene valori per ogni async flow
    private static readonly AsyncLocal<Guid?> _tenantId = new();
    private static readonly AsyncLocal<string?> _tenantName = new();

    public Guid? TenantId => _tenantId.Value;
    public string? TenantName => _tenantName.Value;

    public void SetTenant(Guid tenantId, string tenantName)
    {
        _tenantId.Value = tenantId;
        _tenantName.Value = tenantName;
    }

    public void Clear()
    {
        _tenantId.Value = null;
        _tenantName.Value = null;
    }
}
```

</details>

## Concetti di Apprendimento
- AsyncLocal vs ThreadLocal vs static fields
- Async execution context in .NET
- Thread safety in multi-tenant applications
- Flow-scoped state management

## Risorse Utili
- [AsyncLocal<T> Documentation](https://docs.microsoft.com/en-us/dotnet/api/system.threading.asynclocal-1)
- [Execution Context in .NET](https://devblogs.microsoft.com/pfxteam/executioncontext-vs-synchronizationcontext/)
