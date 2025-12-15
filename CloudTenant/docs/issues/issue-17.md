# Issue #17: Connection String Injection

## Categoria
`Security` - P0 (Security/Data Leak)

## Difficoltà
⭐⭐⭐⭐⭐

## Tempo Stimato
45-60 minuti

## Descrizione del Problema
Durante un penetration test, è stato scoperto che un tenant può manipolare il proprio subdomain/database name per accedere a file di sistema o database di altri tenant.

## Passaggi per Riprodurre
1. Creare un tenant con subdomain "../../admin_db" o simile
2. Il sistema costruisce connection string senza sanitizzazione
3. Potenziale accesso a file/database non autorizzati

## Comportamento Atteso
I nomi database/subdomain dovrebbero essere strettamente validati contro path traversal e injection.

## Comportamento Attuale
`TenantDbContextFactory` costruisce il path del database usando valori non sanitizzati.

## File Coinvolti
- `src/CloudTenant.Infrastructure/MultiTenancy/TenantDbContextFactory.cs`
- `src/CloudTenant.Infrastructure/Services/FileStorageService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Guarda come viene costruita la connection string in `GetConnectionStringAsync`. Il `databaseName` è validato?
</details>

<details>
<summary>Hint 2</summary>
Il commento dice "could contain ../../../etc/passwd or similar". Valida che il nome contenga solo caratteri alfanumerici.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// TenantDbContextFactory.cs
public async Task<string> GetConnectionStringAsync(Guid tenantId, CancellationToken cancellationToken = default)
{
    var tenant = await _masterContext.Tenants
        .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
        ?? throw new InvalidOperationException($"Tenant {tenantId} not found");

    var databaseName = tenant.DatabaseName ?? tenant.Subdomain;

    // Sanitizza e valida il nome database
    databaseName = SanitizeDatabaseName(databaseName);

    var basePath = Path.GetFullPath("./data/tenants");
    var dbPath = Path.GetFullPath(Path.Combine(basePath, $"{databaseName}.db"));

    // Verifica che il path risolto sia ancora dentro la directory base
    if (!dbPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase))
    {
        throw new SecurityException($"Invalid database path detected for tenant {tenantId}");
    }

    return $"Data Source={dbPath}";
}

private static string SanitizeDatabaseName(string name)
{
    // Solo lettere, numeri e underscore
    var sanitized = Regex.Replace(name, @"[^a-zA-Z0-9_]", "");

    if (string.IsNullOrEmpty(sanitized) || sanitized.Length > 50)
    {
        throw new ArgumentException("Invalid database name");
    }

    return sanitized;
}

// FileStorageService.cs - SanitizeFileName
private static string SanitizeFileName(string fileName)
{
    // Rimuovi path traversal
    fileName = Path.GetFileName(fileName); // Rimuove qualsiasi path
    var invalidChars = Path.GetInvalidFileNameChars();
    return string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
}
```

</details>

## Concetti di Apprendimento
- Path traversal attacks
- Input sanitization
- Defense in depth
- Connection string security

## Risorse Utili
- [OWASP Path Traversal](https://owasp.org/www-community/attacks/Path_Traversal)
- [CWE-22: Path Traversal](https://cwe.mitre.org/data/definitions/22.html)
