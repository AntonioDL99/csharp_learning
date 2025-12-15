# CloudTenant - Architettura

## Overview

CloudTenant è una piattaforma SaaS multi-tenant costruita seguendo i principi della Clean Architecture.

## Diagramma dei Layer

```
┌─────────────────────────────────────────────────────────────┐
│                      Presentation Layer                      │
│                   (CloudTenant.Api)                         │
│     Controllers, Middleware, Filters, DTOs                  │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│                    Application Layer                         │
│                (CloudTenant.Application)                     │
│    Services, Commands, Queries, Validators, Interfaces      │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│                      Domain Layer                           │
│                  (CloudTenant.Domain)                       │
│     Entities, Value Objects, Domain Events, Exceptions      │
└────────────────────────────┬────────────────────────────────┘
                             │
                             ▼
┌─────────────────────────────────────────────────────────────┐
│                  Infrastructure Layer                        │
│              (CloudTenant.Infrastructure)                    │
│    EF Core, Repositories, External Services, Caching        │
└─────────────────────────────────────────────────────────────┘
```

## Multi-Tenancy Strategy

### Approccio: Database-per-Tenant (simulato)

```
┌─────────────┐    ┌─────────────┐    ┌─────────────┐
│  Tenant A   │    │  Tenant B   │    │  Tenant C   │
│   (DB A)    │    │   (DB B)    │    │   (DB C)    │
└─────────────┘    └─────────────┘    └─────────────┘
       │                 │                  │
       └─────────────────┼──────────────────┘
                         │
                         ▼
              ┌─────────────────────┐
              │   Master Database   │
              │  (Tenant Registry)  │
              └─────────────────────┘
```

### Tenant Context Flow

```
Request → TenantResolutionMiddleware → TenantContext → Service → Repository → Database
                    │
                    └── Risolve tenant da:
                        - Header X-Tenant-Id
                        - Query parameter
                        - Subdomain
```

## Componenti Principali

### Domain Layer

- **Entities**: `Tenant`, `User`, `Project`, `ProjectTask`, `Invoice`, `UsageRecord`, `AuditLog`
- **Value Objects**: `Money`, `TenantId`
- **Domain Events**: `TenantCreatedEvent`, `UserCreatedEvent`, etc.
- **Interfaces**: `ITenantRepository`, `IUserRepository`, etc.

### Application Layer

- **Services**: Business logic (TenantService, UserService, BillingService)
- **DTOs**: Data transfer objects per API
- **Interfaces**: `ITenantContext`, `ICacheService`, `IEventBus`

### Infrastructure Layer

- **Data**: `ApplicationDbContext`, Entity configurations
- **Repositories**: Implementazioni dei repository
- **Services**: `MemoryCacheService`, `InMemoryEventBus`, `AuditService`
- **MultiTenancy**: `TenantDbContextFactory`

### API Layer

- **Controllers**: REST endpoints
- **Middleware**: `TenantResolutionMiddleware`, `ExceptionHandlingMiddleware`

### Workers

- **BillingBackgroundService**: Generazione fatture mensili
- **UsageMeteringService**: Aggregazione utilizzo
- **TenantCleanupService**: Pulizia tenant disattivati

## Flusso di una Richiesta

```
1. HTTP Request arrives
       │
2. TenantResolutionMiddleware
   - Estrae TenantId da header/query
   - Imposta TenantContext
       │
3. Controller
   - Riceve e valida request
   - Chiama Application Service
       │
4. Application Service
   - Esegue business logic
   - Usa Repository per accesso dati
       │
5. Repository
   - Filtra per TenantId
   - Esegue query su DbContext
       │
6. Response
   - DTO mappato da Entity
   - Restituito al client
```

## Aree con Bug Intenzionali

| Area | Bug |
|------|-----|
| Tenant Isolation | Query senza filtro tenant, context statico |
| Concurrency | Race conditions, missing locks |
| Security | Missing authorization, IDOR, injection |
| Resource Management | Memory leaks, unbounded queues |
| Data Integrity | Missing validation, float precision |

## Testing Strategy

- **Unit Tests**: Logica di business isolata
- **Integration Tests**: API endpoints con database in-memory
- **Tests che Falliscono**: Evidenziano i bug intenzionali

## Deployment

```
┌──────────────────────────────────────────────────────────┐
│                    Load Balancer                         │
└────────────────────────┬─────────────────────────────────┘
                         │
         ┌───────────────┼───────────────┐
         │               │               │
         ▼               ▼               ▼
    ┌─────────┐    ┌─────────┐    ┌─────────┐
    │ API #1  │    │ API #2  │    │ API #3  │
    └─────────┘    └─────────┘    └─────────┘
         │               │               │
         └───────────────┼───────────────┘
                         │
                         ▼
                ┌─────────────────┐
                │    Database     │
                │    (SQLite)     │
                └─────────────────┘
```

## Considerazioni di Sicurezza

- Ogni richiesta deve essere filtrata per tenant
- Gli audit log dovrebbero essere tamper-evident
- Rate limiting su endpoint sensibili
- Input validation e sanitization
- Proper error handling senza information disclosure
