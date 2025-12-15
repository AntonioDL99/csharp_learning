# Issue #22: Insecure Direct Object Reference (IDOR)

## Categoria
`Security` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
35-45 minuti

## Descrizione del Problema
Un utente può accedere a risorse di altri tenant semplicemente cambiando l'ID nella URL. Non c'è verifica che la risorsa richiesta appartenga al tenant dell'utente.

## Passaggi per Riprodurre
1. Come TenantA, creare un progetto (ID: abc-123)
2. Come TenantB, chiamare GET /api/projects/abc-123
3. TenantB può vedere/modificare il progetto di TenantA

## Comportamento Atteso
L'accesso dovrebbe essere negato per risorse non appartenenti al tenant dell'utente.

## Comportamento Attuale
`ProjectService.GetProjectAsync` recupera il progetto senza verificare il tenant.

## File Coinvolti
- `src/CloudTenant.Application/Services/ProjectService.cs`
- `src/CloudTenant.Application/Services/UserService.cs`
- `src/CloudTenant.Infrastructure/Services/FileStorageService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
In `GetProjectAsync`, dopo aver recuperato il progetto, viene verificato che `project.TenantId == _tenantContext.TenantId`?
</details>

<details>
<summary>Hint 2</summary>
Il commento dice "IDOR - no tenant check". Aggiungi la verifica dopo ogni fetch per ID.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// ProjectService.cs
public async Task<ProjectDto?> GetProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
{
    var project = await _unitOfWork.Projects.GetByIdWithTasksAsync(projectId, cancellationToken);

    if (project == null) return null;

    // Verifica tenant isolation
    if (project.TenantId != _tenantContext.TenantId)
    {
        // Log tentativo di accesso non autorizzato
        _logger.LogWarning("IDOR attempt: User tried to access project {ProjectId} from tenant {ProjectTenant} while in tenant {CurrentTenant}",
            projectId, project.TenantId, _tenantContext.TenantId);

        // Restituisci null come se non esistesse (non rivelare esistenza)
        return null;
        // Oppure throw new UnauthorizedTenantAccessException(project.TenantId);
    }

    return await GetProjectDtoAsync(project, cancellationToken);
}

// FileStorageService.cs - DownloadAsync
public async Task<Stream?> DownloadAsync(string storagePath, CancellationToken cancellationToken = default)
{
    if (!File.Exists(storagePath))
        return null;

    // Verifica che il file sia nel path del tenant corrente
    var tenantId = _tenantContext.TenantId;
    var allowedBasePath = Path.GetFullPath(Path.Combine(_basePath, tenantId.ToString()));

    if (!Path.GetFullPath(storagePath).StartsWith(allowedBasePath, StringComparison.OrdinalIgnoreCase))
    {
        _logger.LogWarning("IDOR file access attempt: {Path}", storagePath);
        return null;
    }

    // ... rest of download logic
}
```

</details>

## Concetti di Apprendimento
- IDOR (Insecure Direct Object Reference)
- Tenant-aware data access
- Security logging
- Defense in depth

## Risorse Utili
- [OWASP IDOR](https://owasp.org/www-project-web-security-testing-guide/latest/4-Web_Application_Security_Testing/05-Authorization_Testing/04-Testing_for_Insecure_Direct_Object_References)
- [CWE-639](https://cwe.mitre.org/data/definitions/639.html)
