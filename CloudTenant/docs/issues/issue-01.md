# Issue #1: Cross-Tenant Data Leak in User Query

## Categoria
`Tenant Isolation` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐⭐

## Tempo Stimato
45-60 minuti

## Descrizione del Problema
Un utente di Tenant A ha segnalato di aver visto informazioni di un utente che non appartiene alla sua organizzazione durante la ricerca per email. Questo rappresenta una grave violazione della privacy e dell'isolamento dei tenant.

## Passaggi per Riprodurre
1. Creare due tenant: "TenantA" e "TenantB"
2. In TenantA, creare un utente con email "admin@company.com"
3. Da TenantB, chiamare l'endpoint di login con email "admin@company.com"
4. Osservare che il sistema trova l'utente di TenantA invece di restituire "utente non trovato"

## Comportamento Atteso
Le query degli utenti dovrebbero essere sempre filtrate per TenantId. Un tenant non dovrebbe mai poter vedere o accedere ai dati di un altro tenant.

## Comportamento Attuale
Il metodo `GetByEmailAsync` in `UserRepository` non filtra per tenant, permettendo lookup cross-tenant.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Repositories/UserRepository.cs`
- `src/CloudTenant.Application/Services/UserService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca dove vengono fatte le query sugli utenti per email. C'è un filtro mancante.
</details>

<details>
<summary>Hint 2</summary>
Il metodo `GetByEmailAsync` in `UserRepository` non include il filtro `TenantId` nella query LINQ.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UserRepository.cs - GetByEmailAsync
public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
{
    var tenantId = _tenantContext.TenantId;

    if (tenantId == null)
        throw new InvalidOperationException("Tenant context is required for user lookup");

    return await _context.Users
        .FirstOrDefaultAsync(u =>
            u.Email == email.ToLowerInvariant() &&
            u.TenantId == tenantId.Value,
            cancellationToken);
}
```

</details>

## Concetti di Apprendimento
- Multi-tenancy e isolamento dei dati
- Query filters in Entity Framework Core
- Row-level security patterns
- Defensive programming per applicazioni SaaS

## Risorse Utili
- [EF Core Global Query Filters](https://docs.microsoft.com/en-us/ef/core/querying/filters)
- [Multi-tenant data architecture](https://docs.microsoft.com/en-us/azure/architecture/guide/multitenant/)
