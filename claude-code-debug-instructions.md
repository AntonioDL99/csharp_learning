# Istruzioni per Claude Code: Generatore di Progetti C# da Debuggare

## Obiettivo
Genera progetti C# realistici e complessi contenenti bug intenzionali per esercitazioni di debugging. Ogni progetto deve simulare scenari reali di sviluppo enterprise con architetture moderne.

---

## Istruzioni Generali

### Quando ricevi una richiesta di generare un progetto di debug:

1. **Scegli un dominio realistico** tra:
   - E-commerce (gestione ordini, pagamenti, inventario)
   - Banking/Fintech (transazioni, conti, reporting)
   - Healthcare (gestione pazienti, appuntamenti, cartelle cliniche)
   - Logistics (tracking spedizioni, warehouse management)
   - SaaS multi-tenant (subscription, billing, user management)

2. **Architettura richiesta** (scegli in base alla complessità):
   - Clean Architecture / Onion Architecture
   - CQRS + Event Sourcing
   - Microservizi con message broker
   - Modular Monolith

3. **Stack tecnologico da includere**:
   - .NET 8 o superiore
   - Entity Framework Core con migrations
   - ASP.NET Core Web API / Minimal APIs
   - Background services / Hosted services
   - Caching (Memory/Redis simulation)
   - Message queues (in-memory per simulazione)

---

## Struttura del Progetto

```
NomeProgetto/
├── src/
│   ├── NomeProgetto.Domain/           # Entities, Value Objects, Domain Events
│   ├── NomeProgetto.Application/      # Use Cases, DTOs, Interfaces
│   ├── NomeProgetto.Infrastructure/   # EF Core, External Services, Repositories
│   ├── NomeProgetto.Api/              # Controllers, Middleware, Filters
│   └── NomeProgetto.Workers/          # Background jobs, Event handlers
├── tests/
│   ├── NomeProgetto.UnitTests/
│   └── NomeProgetto.IntegrationTests/
├── docs/
│   └── ARCHITECTURE.md
├── .github/
│   └── ISSUE_TEMPLATE/
│       └── bug_report.md
├── README.md
└── NomeProgetto.sln
```

---

## Categorie di Bug da Inserire

### Livello 1: Bug Concettuali/Logici (3-5 per progetto)
```
Difficoltà: ⭐⭐⭐⭐⭐
Tempo stimato: 30-60 minuti ciascuno
```

- **Race conditions** in operazioni concurrent
- **Deadlock** in transazioni database
- **Memory leaks** da event handlers non rimossi
- **Circular dependencies** tra servizi
- **Incorrect state machine transitions**

### Livello 2: Bug Architetturali (3-4 per progetto)
```
Difficoltà: ⭐⭐⭐⭐
Tempo stimato: 20-40 minuti ciascuno
```

- **N+1 query problems** in EF Core
- **Improper DI lifetime** (Scoped in Singleton)
- **Missing transaction boundaries**
- **Incorrect async/await patterns** (deadlock, fire-and-forget)
- **Cache invalidation errors**

### Livello 3: Bug di Business Logic (4-6 per progetto)
```
Difficoltà: ⭐⭐⭐
Tempo stimato: 15-30 minuti ciascuno
```

- **Off-by-one errors** in paginazione/calcoli
- **Incorrect decimal handling** per valute
- **Timezone bugs** in scheduling
- **Validation bypass** su edge cases
- **Incorrect null handling**

### Livello 4: Bug Sottili (5-8 per progetto)
```
Difficoltà: ⭐⭐
Tempo stimato: 10-20 minuti ciascuno
```

- **String comparison culture issues**
- **Floating point comparison**
- **Collection modified during enumeration**
- **Incorrect LINQ deferred execution**
- **Missing ConfigureAwait in libraries**

---

## Formato Issues GitHub

Per ogni bug, crea un file `.md` nella cartella `docs/issues/` con questo template:

```markdown
# Issue #[NUMERO]: [TITOLO BREVE]

## Categoria
`[Logic | Architecture | Business | Subtle]`

## Difficoltà
⭐⭐⭐ (1-5 stelle)

## Tempo Stimato
XX minuti

## Descrizione del Problema
[Descrizione dal punto di vista dell'utente/tester che ha scoperto il bug]

## Passaggi per Riprodurre
1. [Step 1]
2. [Step 2]
3. ...

## Comportamento Atteso
[Cosa dovrebbe succedere]

## Comportamento Attuale
[Cosa succede invece]

## File Coinvolti
- `path/to/file1.cs`
- `path/to/file2.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
[Suggerimento generico sulla direzione]
</details>

<details>
<summary>Hint 2</summary>
[Suggerimento più specifico]
</details>

<details>
<summary>Soluzione</summary>

```csharp
// Codice corretto con spiegazione
```

</details>

## Concetti di Apprendimento
- [Concetto 1 che questo bug insegna]
- [Concetto 2]

## Risorse Utili
- [Link a documentazione rilevante]
```

---

## Esempio di Progetto Completo

### Progetto: "OrderFlow" - Sistema di Gestione Ordini E-commerce

#### Descrizione
Sistema enterprise per la gestione di ordini, inventario e spedizioni per un e-commerce B2B multi-warehouse.

#### Funzionalità Principali
1. Creazione ordini con validazione inventario real-time
2. Reservation system per stock
3. Workflow di approvazione per ordini sopra soglia
4. Integrazione con corrieri (simulata)
5. Reporting e analytics
6. Sistema di notifiche async

#### Bug Inseriti (15 totali)

**Issue #1: Race Condition nella Reservation**
```csharp
// BUG: Race condition quando due ordini tentano di riservare lo stesso stock
public class StockReservationService
{
    public async Task<bool> ReserveStock(int productId, int quantity)
    {
        var stock = await _repository.GetByProductIdAsync(productId);
        
        if (stock.AvailableQuantity >= quantity)
        {
            // BUG: Nessun lock - altro thread può leggere stesso valore
            stock.AvailableQuantity -= quantity;
            await _repository.UpdateAsync(stock);
            return true;
        }
        return false;
    }
}
```

**Issue #2: Memory Leak in Event Handler**
```csharp
// BUG: Event handler non viene mai rimosso
public class OrderNotificationService : IDisposable
{
    public OrderNotificationService(IEventBus eventBus)
    {
        // BUG: += senza -= in Dispose causa memory leak
        eventBus.OrderCreated += OnOrderCreated;
    }
    
    private void OnOrderCreated(OrderCreatedEvent e) { /* ... */ }
    
    public void Dispose()
    {
        // Manca: _eventBus.OrderCreated -= OnOrderCreated;
    }
}
```

**Issue #3: N+1 Query Problem**
```csharp
// BUG: N+1 queries quando si caricano ordini con items
public async Task<List<OrderDto>> GetOrdersWithItems()
{
    var orders = await _context.Orders.ToListAsync();
    
    return orders.Select(o => new OrderDto
    {
        Id = o.Id,
        // BUG: Ogni accesso a Items causa una query separata
        Items = o.Items.Select(i => new OrderItemDto(i)).ToList()
    }).ToList();
}
```

**Issue #4: Decimal Precision Loss**
```csharp
// BUG: Uso di double invece di decimal per calcoli monetari
public double CalculateOrderTotal(Order order)
{
    double total = 0;
    foreach (var item in order.Items)
    {
        // BUG: double causa errori di precisione con valute
        total += (double)item.Price * item.Quantity;
    }
    // BUG: Arrotondamento errato
    return Math.Round(total, 2);
}
```

**Issue #5: Async Deadlock**
```csharp
// BUG: Deadlock in contesto ASP.NET classico
public class OrderController : Controller
{
    public ActionResult GetOrder(int id)
    {
        // BUG: .Result causa deadlock
        var order = _orderService.GetOrderAsync(id).Result;
        return View(order);
    }
}
```

**Issue #6: Scoped Service in Singleton**
```csharp
// BUG: Scoped DbContext iniettato in Singleton
public class CacheWarmupService : IHostedService
{
    private readonly AppDbContext _context; // BUG: Scoped in Singleton
    
    public CacheWarmupService(AppDbContext context)
    {
        _context = context;
    }
}
```

**Issue #7: Missing Transaction**
```csharp
// BUG: Operazioni multiple senza transazione
public async Task ProcessOrder(Order order)
{
    await _orderRepository.CreateAsync(order);
    // BUG: Se fallisce qui, ordine esiste senza stock decrementato
    await _stockService.DecrementStock(order.Items);
    await _paymentService.ChargeCustomer(order.CustomerId, order.Total);
}
```

**Issue #8: Timezone Bug**
```csharp
// BUG: Confronto date senza considerare timezone
public bool IsOrderExpired(Order order)
{
    // BUG: DateTime.Now vs UTC stored in DB
    return order.ExpirationDate < DateTime.Now;
}
```

**Issue #9: Collection Modified During Enumeration**
```csharp
// BUG: Modifica collezione durante iterazione
public void RemoveExpiredItems(List<CartItem> items)
{
    foreach (var item in items)
    {
        if (item.IsExpired)
        {
            items.Remove(item); // BUG: InvalidOperationException
        }
    }
}
```

**Issue #10: Incorrect Null Propagation**
```csharp
// BUG: Null reference nascosto
public string GetCustomerEmail(Order order)
{
    // BUG: Se Customer è null, NullReferenceException
    return order.Customer?.Email.ToLower();
}
```

---

## Istruzioni di Generazione

Quando generi un nuovo progetto:

1. **Crea la struttura completa** con tutti i file `.csproj`, `Program.cs`, etc.

2. **Inserisci i bug in modo naturale** - il codice deve sembrare scritto da uno sviluppatore reale, non artificialmente buggato.

3. **Documenta ogni bug** in un file issue separato in `docs/issues/`.

4. **Crea un README.md** che:
   - Descriva il progetto
   - Spieghi come buildare e runnare
   - Indichi il numero di bug da trovare (senza rivelarli)
   - Fornisca una checklist di completamento

5. **Includi test che falliscono** (opzionale) - alcuni test che evidenziano i bug quando eseguiti.

6. **Crea un file SOLUTIONS.md** (criptato o in branch separato) con tutte le soluzioni.

---

## Comandi per Claude Code

```
# Genera un nuovo progetto di debug
"Genera un progetto C# di debug nel dominio [DOMINIO] con [NUMERO] bug di difficoltà [LIVELLO]"

# Genera solo nuovi bug per progetto esistente
"Aggiungi [NUMERO] nuovi bug di categoria [CATEGORIA] al progetto [NOME]"

# Genera issue GitHub formattate
"Crea le issue GitHub per tutti i bug del progetto [NOME]"

# Verifica copertura bug
"Analizza il progetto [NOME] e verifica che tutti i bug siano documentati"
```

---

## Livelli di Difficoltà Complessiva del Progetto

### Principiante (10-12 bug)
- 2 bug Logic
- 2 bug Architecture  
- 4 bug Business
- 4 bug Subtle

### Intermedio (15-18 bug)
- 3 bug Logic
- 4 bug Architecture
- 5 bug Business
- 5 bug Subtle

### Avanzato (20-25 bug)
- 5 bug Logic
- 5 bug Architecture
- 6 bug Business
- 6 bug Subtle
- Include bug che richiedono comprensione cross-component

### Expert (25+ bug)
- Include bug che si manifestano solo in produzione
- Bug che richiedono profiling per essere identificati
- Bug in configurazione/deployment
- Security vulnerabilities

---

## Note Importanti

1. **Realismo**: I bug devono essere errori che sviluppatori reali commettono, non puzzle artificiali.

2. **Contesto**: Fornisci sempre abbastanza contesto nel codice circostante per capire l'intento.

3. **Progressione**: I bug dovrebbero avere difficoltà crescente per permettere apprendimento graduale.

4. **Varietà**: Evita di ripetere lo stesso tipo di bug più di 2 volte per progetto.

5. **Documentazione**: Le issue devono essere scritte come se fossero bug report reali di un QA team.
