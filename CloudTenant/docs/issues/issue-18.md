# Issue #18: Optimistic Concurrency Bypass

## Categoria
`Concurrency` - P2 (Functionality)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
35-45 minuti

## Descrizione del Problema
Due utenti che modificano lo stesso progetto contemporaneamente sovrascrivono le modifiche l'uno dell'altro. Il campo "Version" esiste ma non viene applicato a livello database.

## Passaggi per Riprodurre
1. User A carica progetto con Version=1
2. User B carica stesso progetto con Version=1
3. User A salva modifiche → Version diventa 2
4. User B salva modifiche con Version=1 → Dovrebbe fallire ma sovrascrive!

## Comportamento Atteso
La seconda modifica dovrebbe fallire con ConcurrencyException.

## Comportamento Attuale
Il check del version è solo in memoria, non c'è enforcement a livello database.

## File Coinvolti
- `src/CloudTenant.Application/Services/ProjectService.cs`
- `src/CloudTenant.Infrastructure/Data/ApplicationDbContext.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Il check `if (request.Version != project.Version)` avviene in memoria. Ma EF Core non sa che deve usare optimistic concurrency.
</details>

<details>
<summary>Hint 2</summary>
Configura la proprietà come ConcurrencyToken in EF Core. Usa `[ConcurrencyCheck]` o il fluent API `.IsConcurrencyToken()`.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// ApplicationDbContext.cs - OnModelCreating
modelBuilder.Entity<Project>(entity =>
{
    // ... altre configurazioni ...

    // Configura Version come concurrency token
    entity.Property(e => e.Version)
        .IsConcurrencyToken();

    // Oppure usa RowVersion per SQL Server
    // entity.Property(e => e.RowVersion)
    //     .IsRowVersion();
});

// ProjectService.cs - UpdateProjectAsync
public async Task<ProjectDto> UpdateProjectAsync(Guid projectId, UpdateProjectRequest request, CancellationToken cancellationToken = default)
{
    var project = await _unitOfWork.Projects.GetByIdAsync(projectId, cancellationToken)
        ?? throw new ProjectNotFoundException(projectId);

    // ... apply changes ...

    // Non serve check manuale - EF Core gestisce automaticamente
    try
    {
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateConcurrencyException)
    {
        throw new ConcurrencyException("Project", projectId);
    }

    return await GetProjectDtoAsync(project, cancellationToken);
}
```

</details>

## Concetti di Apprendimento
- Optimistic concurrency control
- EF Core concurrency tokens
- Row versioning
- Handling DbUpdateConcurrencyException

## Risorse Utili
- [EF Core Concurrency](https://docs.microsoft.com/en-us/ef/core/saving/concurrency)
- [Optimistic Concurrency Pattern](https://docs.microsoft.com/en-us/ef/core/modeling/concurrency)
