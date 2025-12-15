# CloudTenant - Hints Generici

Suggerimenti per trovare e fixare i bug senza spoiler diretti.

## Categorie di Bug da Cercare

### Tenant Isolation (Issues #1-4)
- Controlla tutte le query che accedono a dati: filtrano per `TenantId`?
- I repository usano sempre il `TenantContext`?
- Come viene gestito il contesto tenant nei background jobs?
- I campi statici sono thread-safe in scenari multi-tenant?

### Billing & Subscription (Issues #5-8)
- Quale tipo di dato usare per calcoli monetari?
- Le operazioni di check-e-update sono atomiche?
- Come gestire le richieste duplicate (idempotency)?
- I limiti di quota sono verificati in modo atomico?

### Resource Management (Issues #9-12)
- Tutte le risorse `IDisposable` vengono rilasciate?
- Gli event handlers vengono rimossi quando non servono più?
- Le code hanno limiti di dimensione?
- Le connessioni vengono restituite al pool?

### Edge Cases (Issues #13-16)
- Cosa succede quando si cancella un'entità con riferimenti?
- Come gestire caratteri Unicode nelle stringhe?
- C'è validazione sulla dimensione dei file?
- Le quote sono verificate prima O dopo le operazioni?

### Security (Issues #17, 21-25)
- Gli input sono sanitizzati contro injection?
- Tutti gli endpoint richiedono autorizzazione?
- L'accesso alle risorse verifica l'appartenenza al tenant?
- Le risposte di errore espongono informazioni sensibili?

### Concurrency (Issues #18-20)
- L'optimistic concurrency è configurato nel DbContext?
- I timestamp sono sempre in UTC?
- L'ordine degli eventi è garantito?

## Pattern da Cercare nel Codice

```csharp
// 🔴 Possibile bug: query senza filtro tenant
_context.Users.FirstOrDefaultAsync(u => u.Email == email);

// 🟢 Corretto: include filtro tenant
_context.Users.FirstOrDefaultAsync(u => u.Email == email && u.TenantId == tenantId);
```

```csharp
// 🔴 Possibile bug: campo statico in contesto multi-thread
private static Guid? _tenantId;

// 🟢 Corretto: usa AsyncLocal
private static readonly AsyncLocal<Guid?> _tenantId = new();
```

```csharp
// 🔴 Possibile bug: float per calcoli monetari
float total = price * quantity;

// 🟢 Corretto: usa decimal
decimal total = price * quantity;
```

```csharp
// 🔴 Possibile bug: check-then-act non atomico
if (count < limit)
{
    count++;
    // Race condition!
}

// 🟢 Corretto: usa transazione o lock
```

## Comandi per la Ricerca

```bash
# Trova tutti i commenti BUG
grep -rn "BUG" src/

# Trova uso di static
grep -rn "private static" src/

# Trova uso di float/double
grep -rn "float\|double" src/

# Trova query senza filtro tenant
grep -rn "FirstOrDefaultAsync\|ToListAsync" src/

# Trova subscribe senza unsubscribe
grep -rn "Subscribe" src/
```

## Ordine Consigliato

1. **Inizia dai bug P0** (Security/Data Leak) - sono i più critici
2. **Passa ai bug di concurrency** - richiedono comprensione del threading
3. **Poi edge cases e resource management** - spesso sono più sottili
4. **Infine i bug minori** - per completare

## Tempo Totale Stimato

- Principiante: 15-20 ore
- Intermedio: 8-12 ore
- Avanzato: 5-8 ore

## Suggerimento Finale

Usa il debugger! Molti bug si manifestano solo in scenari specifici:
- Richieste concorrenti
- Grandi volumi di dati
- Caratteri speciali negli input
- Operazioni cross-tenant

Buona caccia ai bug! 🔍
