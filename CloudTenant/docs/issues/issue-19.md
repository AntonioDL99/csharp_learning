# Issue #19: Audit Logging Inconsistent - Timezone Issues

## Categoria
`Edge Cases` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
I log di audit mostrano timestamp inconsistenti. Alcuni record usano UTC, altri usano l'ora locale del server. Questo rende difficile correlare eventi e creare report accurati.

## Passaggi per Riprodurre
1. Eseguire operazioni da diversi servizi (API, Workers)
2. Esportare i log di audit
3. Alcuni timestamp sono in UTC, altri in fuso orario locale
4. Le query per data range restituiscono risultati inattesi

## Comportamento Atteso
Tutti i timestamp dovrebbero essere in UTC e i filtri dovrebbero convertire appropriatamente.

## Comportamento Attuale
`AuditService` usa `DateTime.UtcNow` ma le query non gestiscono timezone.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Services/AuditService.cs`
- `src/CloudTenant.Api/Controllers/AdminController.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Nel metodo `GetLogsAsync`, i parametri `from` e `to` sono confrontati direttamente con `Timestamp`. Sono nello stesso timezone?
</details>

<details>
<summary>Hint 2</summary>
Usa `DateTimeOffset` invece di `DateTime` per gestire esplicitamente il timezone, oppure converti sempre in UTC prima del confronto.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// AuditService.cs
public async Task LogAsync(string action, string entityType, Guid? entityId, object? oldValues, object? newValues, CancellationToken cancellationToken = default)
{
    var auditLog = new AuditLog
    {
        // ... other properties ...
        Timestamp = DateTime.UtcNow, // Sempre UTC
        CreatedAt = DateTime.UtcNow
    };

    // ... rest of method ...
}

public async Task<IEnumerable<AuditLogEntry>> GetLogsAsync(Guid? tenantId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default)
{
    var query = _context.AuditLogs.AsQueryable();

    if (tenantId.HasValue)
    {
        query = query.Where(l => l.TenantId == tenantId);
    }

    // Converti i parametri in UTC se non lo sono
    if (from.HasValue)
    {
        var fromUtc = from.Value.Kind == DateTimeKind.Utc
            ? from.Value
            : from.Value.ToUniversalTime();
        query = query.Where(l => l.Timestamp >= fromUtc);
    }

    if (to.HasValue)
    {
        var toUtc = to.Value.Kind == DateTimeKind.Utc
            ? to.Value
            : to.Value.ToUniversalTime();
        query = query.Where(l => l.Timestamp <= toUtc);
    }

    // ... rest of method ...
}

// AdminController.cs
[HttpGet("audit-logs")]
public async Task<ActionResult<IEnumerable<AuditLogEntry>>> GetAuditLogs(
    [FromQuery] Guid? tenantId,
    [FromQuery] DateTime? from,
    [FromQuery] DateTime? to,
    CancellationToken cancellationToken)
{
    // Documenta nel API che le date devono essere in UTC
    // Oppure usa DateTimeOffset per chiarezza

    var logs = await _auditService.GetLogsAsync(tenantId, from, to, cancellationToken);
    return Ok(logs);
}
```

</details>

## Concetti di Apprendimento
- DateTime vs DateTimeOffset
- Timezone handling best practices
- UTC normalization
- API design for date parameters

## Risorse Utili
- [DateTime Best Practices](https://docs.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)
- [Handling timezones in .NET](https://nodatime.org/)
