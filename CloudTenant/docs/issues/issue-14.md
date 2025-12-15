# Issue #14: Unicode Handling in Tenant Names

## Categoria
`Edge Cases` - P3 (Minor)

## Difficoltà
⭐⭐

## Tempo Stimato
20-25 minuti

## Descrizione del Problema
Tenant con nomi contenenti caratteri Unicode (es. "Société Générale", "北京公司") hanno problemi di visualizzazione e ricerca. I confronti di stringhe falliscono in modo imprevedibile.

## Passaggi per Riprodurre
1. Creare un tenant con nome "Café Express"
2. Cercare il tenant con "Cafe Express" (senza accent)
3. La ricerca non trova il tenant
4. Alcuni caratteri appaiono corrotti nel database o nelle risposte API

## Comportamento Atteso
I nomi dovrebbero essere normalizzati (NFC) e le ricerche case-insensitive dovrebbero usare culture-aware comparison.

## Comportamento Attuale
I nomi vengono memorizzati senza normalizzazione e i confronti non gestiscono Unicode.

## File Coinvolti
- `src/CloudTenant.Domain/Entities/User.cs`
- `src/CloudTenant.Application/Services/TenantService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca come viene costruito `FullName` nella classe `User`. C'è normalizzazione Unicode?
</details>

<details>
<summary>Hint 2</summary>
Usa `string.Normalize(NormalizationForm.NFC)` per normalizzare e `StringComparer.InvariantCultureIgnoreCase` per confronti.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// User.cs
public string FullName => string.Concat(FirstName, " ", LastName).Normalize(NormalizationForm.NFC);

// TenantService.cs - quando si crea/aggiorna tenant
var tenant = new Tenant
{
    Name = request.Name.Normalize(NormalizationForm.NFC),
    Subdomain = NormalizeSubdomain(request.Subdomain),
    // ...
};

// Per ricerche
public async Task<Tenant?> SearchByNameAsync(string searchTerm)
{
    var normalizedSearch = searchTerm.Normalize(NormalizationForm.NFC);

    return await _context.Tenants
        .FirstOrDefaultAsync(t =>
            EF.Functions.Collate(t.Name, "NOCASE") == normalizedSearch);
}

// Utility
private static string NormalizeSubdomain(string subdomain)
{
    // Remove diacritics for subdomain (ASCII only)
    var normalized = subdomain.Normalize(NormalizationForm.NFD);
    var sb = new StringBuilder();
    foreach (var c in normalized)
    {
        if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            sb.Append(c);
    }
    return sb.ToString().ToLowerInvariant();
}
```

</details>

## Concetti di Apprendimento
- Unicode normalization (NFC, NFD, NFKC, NFKD)
- Culture-aware string comparison
- Database collation
- Internationalization (i18n) best practices

## Risorse Utili
- [Unicode Normalization](https://docs.microsoft.com/en-us/dotnet/api/system.string.normalize)
- [String comparison in .NET](https://docs.microsoft.com/en-us/dotnet/standard/base-types/best-practices-strings)
