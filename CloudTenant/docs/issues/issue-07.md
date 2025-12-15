# Issue #7: Missing Limit Enforcement - Race Condition

## Categoria
`Subscription/Billing` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
35-45 minuti

## Descrizione del Problema
Un tenant con piano Free (limite 3 utenti) è riuscito a creare 5 utenti. L'IT team ha confermato che tutti e 5 gli account sono stati creati quasi simultaneamente durante un import bulk.

## Passaggi per Riprodurre
1. Creare un tenant con MaxUsers = 3, CurrentUserCount = 2
2. Inviare 3 richieste di creazione utente in parallelo
3. Tutte e 3 le richieste potrebbero avere successo, portando a 5 utenti

## Comportamento Atteso
Il sistema dovrebbe permettere solo 1 nuova creazione (fino al limite di 3).

## Comportamento Attuale
Il check del limite e l'incremento del contatore non sono atomici, permettendo race conditions.

## File Coinvolti
- `src/CloudTenant.Application/Services/UserService.cs`
- `src/CloudTenant.Application/Services/ProjectService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Guarda il metodo `CreateUserAsync`. Il check `if (tenant.CurrentUserCount >= tenant.MaxUsers)` e l'incremento `tenant.CurrentUserCount++` sono separati.
</details>

<details>
<summary>Hint 2</summary>
Tra il check e l'incremento, un altro thread può passare lo stesso check. Usa una transazione con lock o un'operazione atomica.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UserService.cs - CreateUserAsync
public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
{
    // Usa una transazione con row lock
    await _unitOfWork.BeginTransactionAsync(cancellationToken);

    try
    {
        // Query con lock
        var tenant = await _unitOfWork.Tenants.GetByIdForUpdateAsync(tenantId, cancellationToken);

        // Double-check dentro la transazione
        if (tenant.CurrentUserCount >= tenant.MaxUsers)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw new TenantLimitExceededException("users", tenant.MaxUsers);
        }

        // Crea utente e incrementa atomicamente
        tenant.CurrentUserCount++;
        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _unitOfWork.CommitTransactionAsync(cancellationToken);

        return MapToDto(user);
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
- Check-then-act race conditions
- Database transactions e isolation levels
- Pessimistic vs optimistic locking
- Atomic operations

## Risorse Utili
- [Transaction isolation levels](https://docs.microsoft.com/en-us/sql/connect/jdbc/understanding-isolation-levels)
- [EF Core Transactions](https://docs.microsoft.com/en-us/ef/core/saving/transactions)
