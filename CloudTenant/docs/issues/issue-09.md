# Issue #9: Connection Pool Exhaustion / Memory Leak

## Categoria
`Resource Management` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
35-45 minuti

## Descrizione del Problema
Dopo alcune ore di operatività, il servizio di metering inizia a rallentare drasticamente e alla fine smette di rispondere. Il monitoraggio mostra un costante aumento nell'uso della memoria.

## Passaggi per Riprodurre
1. Eseguire il `UsageService` in un loop
2. Chiamare `RecordUsageAsync` 1000 volte
3. Osservare che `_activeConnections.Count` cresce continuamente
4. La memoria non viene mai rilasciata

## Comportamento Atteso
Le risorse dovrebbero essere rilasciate dopo l'uso. Le connessioni dovrebbero essere restituite al pool.

## Comportamento Attuale
`UsageService` aggiunge oggetti a `_activeConnections` ma non li rimuove mai.

## File Coinvolti
- `src/CloudTenant.Application/Services/UsageService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `_activeConnections.Add` in `UsageService`. C'è un corrispondente `Remove`?
</details>

<details>
<summary>Hint 2</summary>
Il commento dice "Connection never removed from list - memory leak". Usa un pattern `using` o `try-finally` per garantire la pulizia.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UsageService.cs
public async Task RecordUsageAsync(RecordUsageRequest request, CancellationToken cancellationToken = default)
{
    var tenantId = _tenantContext.TenantId
        ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

    // Usa using per garantire pulizia
    using var connection = CreateConnection();

    try
    {
        // Operazioni con la connessione
        await ProcessUsageAsync(connection, request, cancellationToken);
    }
    finally
    {
        // Non serve più tracciare manualmente
    }
}

// Oppure se serve tracking esplicito:
private async Task WithConnectionAsync(Func<object, Task> action)
{
    var connection = new object();
    _activeConnections.Add(connection);
    try
    {
        await action(connection);
    }
    finally
    {
        _activeConnections.Remove(connection);
    }
}
```

</details>

## Concetti di Apprendimento
- IDisposable pattern
- Resource management in .NET
- Connection pooling
- Memory leak detection

## Risorse Utili
- [IDisposable Interface](https://docs.microsoft.com/en-us/dotnet/api/system.idisposable)
- [Detecting memory leaks](https://docs.microsoft.com/en-us/dotnet/core/diagnostics/debug-memory-leak)
