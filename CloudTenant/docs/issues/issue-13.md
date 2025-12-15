# Issue #13: Tenant Deletion with Active Users

## Categoria
`Edge Cases` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
30-40 minuti

## Descrizione del Problema
Dopo la cancellazione di un tenant, gli utenti di quel tenant possono ancora effettuare il login e le loro sessioni esistenti continuano a funzionare, accedendo a dati orfani.

## Passaggi per Riprodurre
1. Creare un tenant con utenti, progetti e file
2. Cancellare il tenant tramite API
3. Provare a effettuare il login con un utente del tenant cancellato
4. Le risorse correlate (progetti, file) rimangono nel database

## Comportamento Atteso
Prima di cancellare un tenant, il sistema dovrebbe verificare e gestire tutte le risorse correlate.

## Comportamento Attuale
`TenantService.DeleteTenantAsync` cancella solo il record tenant senza verificare dipendenze.

## File Coinvolti
- `src/CloudTenant.Application/Services/TenantService.cs`
- `src/CloudTenant.Workers/Jobs/TenantCleanupService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Il metodo `DeleteTenantAsync` ha un commento che indica il problema. Cosa dovrebbe verificare prima di cancellare?
</details>

<details>
<summary>Hint 2</summary>
Dovrebbe controllare: utenti attivi, progetti, fatture pending, file nel storage. Usa soft-delete o cascade delete appropriato.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// TenantService.cs
public async Task DeleteTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
{
    var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
        ?? throw new TenantNotFoundException(tenantId);

    // Verifica risorse attive
    var activeUsers = await _unitOfWork.Users.GetUserCountByTenantAsync(tenantId, cancellationToken);
    if (activeUsers > 0)
    {
        throw new DomainException("TENANT_HAS_USERS",
            $"Cannot delete tenant with {activeUsers} active users. Deactivate users first.");
    }

    var activeProjects = await _unitOfWork.Projects.GetProjectCountByTenantAsync(tenantId, cancellationToken);
    if (activeProjects > 0)
    {
        throw new DomainException("TENANT_HAS_PROJECTS",
            $"Cannot delete tenant with {activeProjects} projects. Archive projects first.");
    }

    // Verifica fatture pending
    // var pendingInvoices = await _billingService.GetPendingInvoicesCountAsync(tenantId);
    // ...

    // Pulisci file storage
    // await _fileService.DeleteTenantFilesAsync(tenantId);

    await _unitOfWork.Tenants.DeleteAsync(tenantId, cancellationToken);
    await _unitOfWork.SaveChangesAsync(cancellationToken);
}
```

</details>

## Concetti di Apprendimento
- Data integrity e referential integrity
- Soft delete vs hard delete
- Cascade delete considerations
- Resource cleanup in multi-tenant systems

## Risorse Utili
- [Soft Delete Pattern](https://www.thereformedprogrammer.net/ef-core-in-depth-soft-deleting-data-with-global-query-filters/)
- [EF Core Cascade Delete](https://docs.microsoft.com/en-us/ef/core/saving/cascade-delete)
