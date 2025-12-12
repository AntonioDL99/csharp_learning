# Prompt Pronti per Claude Code - Progetti C# Debug

## Prompt 1: E-Commerce Order Management (Intermedio)

```
Crea un progetto C# completo chiamato "ShopFlow" - un sistema di gestione ordini e-commerce.

REQUISITI ARCHITETTURALI:
- .NET 8, Clean Architecture
- Entity Framework Core con SQLite (per facilità di setup)
- ASP.NET Core Minimal APIs
- MediatR per CQRS
- FluentValidation

FUNZIONALITÀ:
1. CRUD Prodotti con categorie
2. Gestione carrello con expiration
3. Checkout con validazione stock
4. Sistema di sconti e coupon
5. Background job per pulizia carrelli abbandonati
6. Notifiche ordine (simulato)

BUG DA INSERIRE (18 totali):
- 3 Race Conditions (stock reservation, coupon usage, cart update)
- 2 Memory Leaks (event handlers, timer non disposed)
- 3 N+1 Queries 
- 2 Async/Await bugs (deadlock, missing ConfigureAwait)
- 2 Decimal precision bugs (calcolo totali, sconti percentuali)
- 2 Null reference bugs nascosti
- 2 Timezone bugs (expiration carrello, date ordine)
- 2 Validation bypass bugs

Per ogni bug:
1. Inseriscilo nel codice in modo naturale
2. Crea un file docs/issues/issue-XX.md con il template standard
3. Il bug deve essere riproducibile con test o chiamate API

OUTPUT ATTESO:
- Soluzione .sln completa e compilabile
- README con istruzioni setup
- 18 file issue in docs/issues/
- File HINTS.md con suggerimenti generici
- File SOLUTIONS.md con tutte le fix (da tenere nascosto)
```

---

## Prompt 2: Banking Transaction System (Avanzato)

```
Crea un progetto C# chiamato "SecureBank" - sistema di transazioni bancarie.

REQUISITI:
- .NET 8
- Domain-Driven Design con Aggregates
- Event Sourcing (implementazione semplificata in-memory)
- CQRS con proiezioni
- Saga pattern per transazioni distribuite

DOMINI:
1. Account Management (apertura, chiusura, limiti)
2. Transactions (depositi, prelievi, trasferimenti)
3. Audit & Compliance (logging, reporting)
4. Fraud Detection (regole base simulato)

BUG DA INSERIRE (22 totali):

CRITICAL (richiede deep debugging):
- 1 Deadlock in trasferimento tra conti
- 1 Event ordering bug in event sourcing
- 1 Saga compensation failure
- 1 Projection sync bug

MAJOR:
- 2 Race conditions su balance update
- 2 Transaction isolation bugs
- 1 Decimal overflow su grandi importi
- 2 Missing idempotency su retry

MODERATE:
- 3 Business rule bypass (limiti, orari, etc.)
- 2 Audit logging inconsistente
- 2 Date/timezone bugs

MINOR:
- 2 Validation edge cases
- 2 Error handling incompleto

Struttura issue con severity labels:
- 🔴 CRITICAL
- 🟠 MAJOR  
- 🟡 MODERATE
- 🟢 MINOR
```

---

## Prompt 3: Healthcare Appointment System (Intermedio-Avanzato)

```
Crea "MediBook" - sistema prenotazione appuntamenti medici.

ARCHITETTURA:
- .NET 8 Modular Monolith
- Ogni modulo con proprio DbContext
- Event-driven communication tra moduli
- Background processing per reminder

MODULI:
1. Patients (anagrafica, storia medica)
2. Doctors (disponibilità, specializzazioni)
3. Appointments (prenotazione, cancellazione, rescheduling)
4. Notifications (email/SMS simulato)
5. Billing (fatturazione base)

BUG DA INSERIRE (20 totali):

CONCURRENCY (5):
- Double booking stesso slot
- Race condition su cancellazione
- Stale read su disponibilità
- Lost update su modifica appointment
- Phantom read in ricerca slot

DATA INTEGRITY (5):
- Cascade delete mancante
- Orphan records su cancellazione
- Inconsistenza cross-module
- Missing foreign key enforcement
- Duplicate entry su retry

BUSINESS LOGIC (5):
- Overlap check incorretto
- Timezone conversion errata
- Buffer time non rispettato
- Recurring appointment bug
- Holiday/weekend check mancante

ASYNC/PERFORMANCE (5):
- N+1 in dashboard dottore
- Memory leak in notification service
- Async void in event handler
- Missing cancellation token propagation
- Unbounded queue growth

Ogni issue deve includere:
- Scenario di test che lo riproduce
- Log/trace che mostrano il problema
- Impact assessment
```

---

## Prompt 4: Multi-tenant SaaS Platform (Expert)

```
Crea "CloudTenant" - piattaforma SaaS multi-tenant per project management.

REQUISITI TECNICI:
- .NET 8
- Multi-tenancy con database-per-tenant
- Row-level security alternativo
- Background jobs per-tenant
- Caching con tenant isolation

FUNZIONALITÀ:
1. Tenant onboarding/offboarding
2. User management per tenant
3. Projects & Tasks CRUD
4. File storage (simulato)
5. Billing & Metering
6. Admin dashboard cross-tenant

BUG DA INSERIRE (25 totali):

TENANT ISOLATION BUGS (5) - CRITICI:
- Cross-tenant data leak in query
- Missing tenant filter in background job
- Cache key collision tra tenant
- Tenant context loss in async flow
- Connection string injection

SUBSCRIPTION/BILLING (4):
- Race condition su usage metering
- Incorrect proration calculation
- Missing limit enforcement
- Double charge on retry

RESOURCE MANAGEMENT (4):
- Connection pool exhaustion
- Memory leak per tenant
- Unbounded tenant growth
- File storage quota bypass

CONCURRENCY (4):
- Optimistic concurrency bypass
- Distributed lock failure
- Event processing out-of-order
- Idempotency key collision

EDGE CASES (4):
- Tenant deletion with active users
- Timezone in multi-region
- Unicode handling in tenant names
- Large payload handling

SECURITY (4):
- Broken access control
- Insecure direct object reference
- Missing rate limiting
- Audit log tampering possibility

PRIORITÀ ISSUE:
P0 (Security/Data Leak): Fix immediately
P1 (Data Loss Risk): Fix within sprint
P2 (Functionality): Fix within milestone
P3 (Minor): Backlog
```

---

## Prompt 5: Quick Debug Exercises (Principiante)

```
Crea "DebugDojo" - collezione di 10 esercizi di debug isolati.

Ogni esercizio è una classe/progetto indipendente con UN bug specifico.
Tempo target: 5-15 minuti per esercizio.

ESERCIZI:

1. StringComparer
   - Bug: Culture-sensitive string comparison
   - Scenario: Sorting nomi con caratteri speciali

2. DateCalculator  
   - Bug: DateTime.Now vs UtcNow
   - Scenario: Calcolo durata evento cross-timezone

3. MoneyHandler
   - Bug: float invece di decimal
   - Scenario: Somma importi che non torna

4. CollectionProcessor
   - Bug: Modifica durante iterazione
   - Scenario: Rimozione elementi filtrati

5. AsyncProcessor
   - Bug: async void exception
   - Scenario: Errore che "scompare"

6. CacheManager
   - Bug: Missing thread safety
   - Scenario: Corrupted cache under load

7. ConfigLoader
   - Bug: IDisposable non disposed
   - Scenario: File handle leak

8. EventPublisher
   - Bug: Event handler memory leak
   - Scenario: Subscriber count sempre crescente

9. QueryBuilder
   - Bug: SQL injection (parameterizzazione)
   - Scenario: Input malevolo

10. Paginator
    - Bug: Off-by-one
    - Scenario: Ultima pagina vuota o mancante

Ogni esercizio include:
- File .cs con il bug
- File test che riproduce il problema
- File issue con hints progressivi
```

---

## Prompt per Generare Solo Bug Aggiuntivi

```
Ho un progetto C# esistente chiamato [NOME].
Analizza la struttura e aggiungi [N] nuovi bug realistici.

Per ogni bug:
1. Identifica un punto naturale nel codice esistente
2. Introduci il bug in modo che sembri un errore di sviluppatore
3. Crea il file issue corrispondente
4. Assicurati che il bug sia riproducibile

Categorie richieste:
- [X] bug di concorrenza
- [X] bug di business logic
- [X] bug di performance
- [X] bug sottili

Non modificare la funzionalità principale del progetto.
```

---

## Prompt per Verifica e Documentazione

```
Analizza il progetto [NOME] e:

1. Verifica che ogni bug documentato in docs/issues/ sia effettivamente presente nel codice
2. Verifica che il codice compili e i test esistenti passino (eccetto quelli che devono fallire)
3. Crea un file PROGRESS.md con checklist dei bug
4. Genera un DIFFICULTY_RANKING.md ordinando i bug per difficoltà stimata
5. Crea test cases per ogni bug che permettano di verificare quando è stato fixato
```

---

## Tips per Uso Efficace

1. **Inizia semplice**: Usa il Prompt 5 per familiarizzare con il formato
2. **Aumenta gradualmente**: Passa ai progetti completi quando sei comfortable
3. **Usa i hints**: Non guardare subito le soluzioni
4. **Time-box**: Dai un limite di tempo per ogni bug
5. **Documenta**: Scrivi le tue soluzioni prima di vedere quelle ufficiali
6. **Review**: Dopo aver fixato, rivedi perché il bug esisteva

## Comandi Utili Post-Generazione

```bash
# Build del progetto
dotnet build

# Run dei test (alcuni falliranno - sono i bug!)
dotnet test

# Cerca tutti i TODO/BUG comments (hint nascosti)
grep -r "TODO\|BUG\|FIXME" src/

# Conta i bug trovati
ls docs/issues/*.md | wc -l
```
