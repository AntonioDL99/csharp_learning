# Issue #24: Audit Log Tampering Possibility

## Categoria
`Security` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
40-50 minuti

## Descrizione del Problema
I log di audit possono essere modificati senza lasciare traccia. Non c'è hash di integrità per verificare che i record non siano stati alterati. Un attaccante con accesso al database potrebbe cancellare le proprie tracce.

## Passaggi per Riprodurre
1. Eseguire un'azione che genera un audit log
2. Modificare direttamente il record nel database
3. Non c'è modo di rilevare la manomissione

## Comportamento Atteso
Ogni record di audit dovrebbe avere un hash di integrità calcolato sui dati e sulla entry precedente (blockchain-like).

## Comportamento Attuale
Il campo `IntegrityHash` esiste ma è sempre null.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Services/AuditService.cs`
- `src/CloudTenant.Domain/Entities/AuditLog.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `IntegrityHash` in `AuditService`. Come viene calcolato?
</details>

<details>
<summary>Hint 2</summary>
L'hash viene impostato a `null`. Implementa un calcolo che include i dati del log e (opzionalmente) l'hash del record precedente.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// AuditService.cs
public async Task LogAsync(string action, string entityType, Guid? entityId, object? oldValues, object? newValues, CancellationToken cancellationToken = default)
{
    // Ottieni l'hash dell'ultimo record (per catena)
    var lastHash = await _context.AuditLogs
        .OrderByDescending(l => l.CreatedAt)
        .Select(l => l.IntegrityHash)
        .FirstOrDefaultAsync(cancellationToken);

    var auditLog = new AuditLog
    {
        Id = Guid.NewGuid(),
        TenantId = _tenantContext.TenantId,
        Action = action,
        EntityType = entityType,
        EntityId = entityId,
        OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues) : null,
        NewValues = newValues != null ? JsonSerializer.Serialize(newValues) : null,
        Timestamp = DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow
    };

    // Calcola hash di integrità
    auditLog.IntegrityHash = CalculateIntegrityHash(auditLog, lastHash);

    await _context.AuditLogs.AddAsync(auditLog, cancellationToken);
    await _context.SaveChangesAsync(cancellationToken);
}

private static string CalculateIntegrityHash(AuditLog log, string? previousHash)
{
    var dataToHash = $"{previousHash ?? "GENESIS"}|{log.Id}|{log.TenantId}|{log.Action}|{log.EntityType}|{log.EntityId}|{log.OldValues}|{log.NewValues}|{log.Timestamp:O}";

    using var sha256 = SHA256.Create();
    var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(dataToHash));
    return Convert.ToBase64String(hashBytes);
}

// Metodo per verificare integrità
public async Task<bool> VerifyIntegrityAsync(CancellationToken cancellationToken = default)
{
    var logs = await _context.AuditLogs.OrderBy(l => l.CreatedAt).ToListAsync(cancellationToken);

    string? previousHash = null;
    foreach (var log in logs)
    {
        var expectedHash = CalculateIntegrityHash(log, previousHash);
        if (log.IntegrityHash != expectedHash)
        {
            return false; // Tampering detected!
        }
        previousHash = log.IntegrityHash;
    }

    return true;
}
```

</details>

## Concetti di Apprendimento
- Audit log integrity
- Hash chains / blockchain concepts
- Tamper-evident logging
- Cryptographic hashing

## Risorse Utili
- [Tamper-evident logging](https://www.usenix.org/legacy/event/sec09/tech/full_papers/crosby.pdf)
- [OWASP Logging Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html)
