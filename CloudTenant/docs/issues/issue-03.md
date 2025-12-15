# Issue #3: Cache Key Collision Between Tenants

## Categoria
`Tenant Isolation` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐⭐

## Tempo Stimato
45-60 minuti

## Descrizione del Problema
Un cliente enterprise ha segnalato che a volte vede dati di configurazione che non corrispondono alla propria organizzazione. Dopo indagine, si è scoperto che due tenant con lo stesso pattern di chiavi cache stavano condividendo dati cached.

## Passaggi per Riprodurre
1. Creare TenantA e TenantB
2. Da TenantA, fare una richiesta che popola la cache con chiave "tenant_settings"
3. Da TenantB, fare la stessa richiesta
4. TenantB riceve i dati cached di TenantA

## Comportamento Atteso
Le chiavi cache dovrebbero includere il TenantId come prefisso per garantire l'isolamento: `{tenantId}:tenant_settings`

## Comportamento Attuale
Il `MemoryCacheService` usa le chiavi senza prefisso tenant, causando collisioni.

## File Coinvolti
- `src/CloudTenant.Infrastructure/Caching/MemoryCacheService.cs`
- `src/CloudTenant.Application/Services/TenantService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Controlla come vengono costruite le chiavi cache nel `MemoryCacheService`. Includono il TenantId?
</details>

<details>
<summary>Hint 2</summary>
Il `_tenantContext.TenantId` è disponibile ma non viene usato per costruire la chiave. Inoltre, dopo l'update del tenant, la cache non viene invalidata.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// MemoryCacheService.cs
public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
{
    var cacheKey = BuildTenantKey(key);
    _cache.TryGetValue(cacheKey, out T? value);
    return Task.FromResult(value);
}

public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
{
    var cacheKey = BuildTenantKey(key);
    // ... rest of implementation
}

private string BuildTenantKey(string key)
{
    var tenantId = _tenantContext.TenantId;
    return tenantId.HasValue ? $"{tenantId}:{key}" : key;
}

// TenantService.cs - UpdateTenantAsync
// Aggiungere alla fine del metodo:
await _cacheService.RemoveAsync($"tenant_{tenantId}", cancellationToken);
```

</details>

## Concetti di Apprendimento
- Cache isolation in multi-tenant applications
- Cache key design patterns
- Cache invalidation strategies
- Data leakage prevention

## Risorse Utili
- [Caching guidance](https://docs.microsoft.com/en-us/azure/architecture/best-practices/caching)
- [Multi-tenant caching patterns](https://docs.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/cache)
