# CloudTenant - Multi-Tenant SaaS Platform

Un progetto C# di debugging avanzato che simula una piattaforma SaaS multi-tenant per project management. Contiene **25 bug intenzionali** di varia difficoltà per esercitazioni di debugging.

## Descrizione

CloudTenant è un sistema enterprise multi-tenant che include:

- **Tenant Management**: Onboarding/offboarding di organizzazioni
- **User Management**: Gestione utenti per tenant con ruoli
- **Project & Task Management**: CRUD progetti e task
- **File Storage**: Upload/download file (simulato)
- **Billing & Metering**: Fatturazione e tracking utilizzo
- **Admin Dashboard**: Gestione cross-tenant

## Architettura

Il progetto segue la **Clean Architecture** con i seguenti layer:

```
CloudTenant/
├── src/
│   ├── CloudTenant.Domain/        # Entities, Value Objects, Interfaces
│   ├── CloudTenant.Application/   # Services, DTOs, Use Cases
│   ├── CloudTenant.Infrastructure/# EF Core, Repositories, External Services
│   ├── CloudTenant.Api/           # Controllers, Middleware
│   └── CloudTenant.Workers/       # Background Jobs
├── tests/
│   ├── CloudTenant.UnitTests/
│   └── CloudTenant.IntegrationTests/
└── docs/
    └── issues/                    # 25 bug documentati
```

## Stack Tecnologico

- .NET 8
- Entity Framework Core + SQLite
- ASP.NET Core Web API
- Clean Architecture
- Background Services (Hosted Services)
- In-memory caching e event bus

## Setup

### Prerequisiti

- .NET 8 SDK
- Visual Studio 2022 / VS Code / Rider

### Build

```bash
cd CloudTenant
dotnet restore
dotnet build
```

### Run API

```bash
cd src/CloudTenant.Api
dotnet run
```

L'API sarà disponibile su `https://localhost:5001` (o `http://localhost:5000`).

### Run Tests

```bash
dotnet test
```

**Nota**: Alcuni test falliranno intenzionalmente - evidenziano i bug da correggere!

### Swagger UI

Accedi a `https://localhost:5001/swagger` per esplorare le API.

## Bug Challenge

Questo progetto contiene **25 bug intenzionali** suddivisi in categorie:

| Categoria | Quantità | Priorità |
|-----------|----------|----------|
| Tenant Isolation | 5 | P0 - Critico |
| Subscription/Billing | 4 | P1 |
| Resource Management | 4 | P1-P2 |
| Concurrency | 4 | P2 |
| Edge Cases | 4 | P2-P3 |
| Security | 4 | P0-P2 |

### Come Procedere

1. **Leggi i file issue** in `docs/issues/` - ogni bug è documentato con:
   - Descrizione del problema
   - Passaggi per riprodurre
   - Comportamento atteso vs attuale
   - File coinvolti
   - Hints progressivi (spoiler!)
   - Soluzione

2. **Non guardare subito le soluzioni!** Prova a trovare e fixare i bug da solo.

3. **Usa i test** come guida - alcuni test evidenziano i bug.

4. **Time-box** il tuo lavoro - ogni bug ha un tempo stimato.

## Checklist di Completamento

- [ ] Issue #1: Cross-Tenant Data Leak in Query
- [ ] Issue #2: Missing Tenant Filter in Background Job
- [ ] Issue #3: Cache Key Collision
- [ ] Issue #4: Tenant Context Loss in Async Flow
- [ ] Issue #5: Race Condition on Usage Metering
- [ ] Issue #6: Float Precision in Proration
- [ ] Issue #7: Limit Enforcement Race Condition
- [ ] Issue #8: Double Charge on Retry
- [ ] Issue #9: Connection Pool / Memory Leak
- [ ] Issue #10: Event Handler Memory Leak
- [ ] Issue #11: Event Processing Out-of-Order
- [ ] Issue #12: Unbounded Queue Growth
- [ ] Issue #13: Tenant Deletion with Active Resources
- [ ] Issue #14: Unicode Handling
- [ ] Issue #15: Large Payload Handling
- [ ] Issue #16: File Storage Quota Bypass
- [ ] Issue #17: Connection String Injection
- [ ] Issue #18: Optimistic Concurrency Bypass
- [ ] Issue #19: Audit Logging Timezone Issues
- [ ] Issue #20: Usage Query Timezone Bug
- [ ] Issue #21: Broken Access Control
- [ ] Issue #22: IDOR Vulnerability
- [ ] Issue #23: Missing Rate Limiting
- [ ] Issue #24: Audit Log Tampering
- [ ] Issue #25: Information Disclosure

## Livello di Difficoltà

⭐ - 10-15 minuti
⭐⭐ - 15-25 minuti
⭐⭐⭐ - 25-35 minuti
⭐⭐⭐⭐ - 35-50 minuti
⭐⭐⭐⭐⭐ - 45-90 minuti

## Comandi Utili

```bash
# Build del progetto
dotnet build

# Run dei test
dotnet test

# Run con watch
dotnet watch run --project src/CloudTenant.Api

# Cerca bug markers nel codice
grep -r "BUG" src/
```

## Risorse

- Ogni issue in `docs/issues/` contiene link a documentazione rilevante
- Vedi `HINTS.md` per suggerimenti generici senza spoiler
- Vedi `SOLUTIONS.md` per tutte le soluzioni (attenzione: spoiler!)

## Obiettivo Formativo

Questo progetto insegna:

- Multi-tenancy patterns e isolamento dati
- Concurrency e race conditions in .NET
- Security best practices (OWASP Top 10)
- Clean Architecture e DDD
- Error handling e logging
- Testing di applicazioni enterprise

Buon debugging! 🐛
