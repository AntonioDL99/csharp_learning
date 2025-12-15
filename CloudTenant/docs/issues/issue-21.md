# Issue #21: Broken Access Control - No Authorization

## Categoria
`Security` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
40-50 minuti

## Descrizione del Problema
Gli endpoint API non verificano che l'utente autenticato abbia i permessi per eseguire l'operazione. Un utente viewer può modificare progetti, un utente di un tenant può listare tutti i tenant.

## Passaggi per Riprodurre
1. Autenticarsi come utente con ruolo "Viewer"
2. Chiamare DELETE /api/projects/{id}
3. L'operazione viene eseguita senza controllo dei permessi

## Comportamento Atteso
Ogni endpoint dovrebbe verificare ruolo e appartenenza al tenant.

## Comportamento Attuale
I controller non hanno attributi `[Authorize]` e non verificano i permessi.

## File Coinvolti
- `src/CloudTenant.Api/Controllers/TenantsController.cs`
- `src/CloudTenant.Api/Controllers/UsersController.cs`
- `src/CloudTenant.Api/Controllers/ProjectsController.cs`
- `src/CloudTenant.Api/Controllers/AdminController.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `[Authorize]` nei controller. Quanti ne trovi?
</details>

<details>
<summary>Hint 2</summary>
Non ci sono attributi di autorizzazione. Aggiungi `[Authorize]` e crea policy per ruoli specifici. Verifica anche la tenant ownership nei service.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// Program.cs - Configurazione
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("TenantAdmin", policy =>
        policy.RequireRole("Admin", "Owner"));
    options.AddPolicy("SystemAdmin", policy =>
        policy.RequireClaim("IsSystemAdmin", "true"));
});

// TenantsController.cs
[ApiController]
[Route("api/[controller]")]
[Authorize] // Richiede autenticazione per tutti gli endpoint
public class TenantsController : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "SystemAdmin")] // Solo admin di sistema
    public async Task<ActionResult<IEnumerable<TenantDto>>> GetAll(...)

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "SystemAdmin")]
    public async Task<IActionResult> Delete(Guid id, ...)
}

// UserService.cs - Verifica tenant ownership
public async Task<UserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
{
    var user = await _unitOfWork.Users.GetByIdAsync(userId, cancellationToken);
    if (user == null) return null;

    // Verifica che l'utente appartenga al tenant corrente
    if (user.TenantId != _tenantContext.TenantId)
    {
        throw new UnauthorizedTenantAccessException(user.TenantId);
    }

    return MapToDto(user);
}

// AdminController.cs
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SystemAdmin")] // Admin sistema per tutto il controller
public class AdminController : ControllerBase
```

</details>

## Concetti di Apprendimento
- Authorization vs Authentication
- Role-based access control (RBAC)
- Claims-based authorization
- Multi-tenant authorization patterns

## Risorse Utili
- [ASP.NET Core Authorization](https://docs.microsoft.com/en-us/aspnet/core/security/authorization/)
- [OWASP Broken Access Control](https://owasp.org/Top10/A01_2021-Broken_Access_Control/)
