# Issue #16: File Storage Quota Bypass

## Categoria
`Resource Management` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
35-45 minuti

## Descrizione del Problema
Un tenant con limite storage di 1GB è riuscito a caricare 3GB di file. Le richieste di upload erano concorrenti e tutte sono passate la validazione della quota.

## Passaggi per Riprodurre
1. Creare tenant con MaxStorageBytes = 1GB, CurrentStorageUsed = 900MB
2. Inviare 5 richieste parallele di upload da 100MB ciascuna
3. Tutte le richieste passano il check perché il contatore non è ancora aggiornato

## Comportamento Atteso
Il sistema dovrebbe garantire atomicamente che la somma dei file non superi la quota.

## Comportamento Attuale
Il check della quota in `FileService` avviene prima dell'upload, ma l'incremento del contatore avviene dopo.

## File Coinvolti
- `src/CloudTenant.Application/Services/FileService.cs`
- `src/CloudTenant.Infrastructure/Services/FileStorageService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
In `UploadFileAsync`, il check `CurrentStorageUsed + fileSize > MaxStorageBytes` avviene prima dell'upload. Cosa succede se due upload iniziano contemporaneamente?
</details>

<details>
<summary>Hint 2</summary>
Il pattern è: check → upload (lungo) → increment. Usa una prenotazione atomica dello spazio prima dell'upload.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// FileService.cs
public async Task<ProjectFile> UploadFileAsync(...)
{
    await _unitOfWork.BeginTransactionAsync(cancellationToken);

    try
    {
        // Lock e verifica atomica
        var tenant = await _unitOfWork.Tenants.GetByIdForUpdateAsync(tenantId, cancellationToken);

        if (tenant.CurrentStorageUsed + fileSize > tenant.MaxStorageBytes)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw new TenantLimitExceededException("storage", ...);
        }

        // PRENOTA lo spazio PRIMA dell'upload
        tenant.CurrentStorageUsed += fileSize;
        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            // Ora fai l'upload
            var storagePath = await _storageService.UploadAsync(tenantId, fileName, content, cancellationToken);

            // Crea record file
            var file = new ProjectFile { /* ... */ };
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return file;
        }
        catch
        {
            // Upload fallito - rilascia lo spazio prenotato
            tenant.CurrentStorageUsed -= fileSize;
            await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            throw;
        }
    }
    catch
    {
        await _unitOfWork.RollbackTransactionAsync(cancellationToken);
        throw;
    }
}
```

</details>

## Concetti di Apprendimento
- Resource reservation pattern
- Optimistic vs pessimistic locking
- Transaction compensation
- Quota enforcement in distributed systems

## Risorse Utili
- [Saga Pattern](https://docs.microsoft.com/en-us/azure/architecture/reference-architectures/saga/saga)
- [Compensating Transaction](https://docs.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
