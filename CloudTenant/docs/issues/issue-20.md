# Issue #20: Timezone Bug in Usage Queries

## Categoria
`Edge Cases` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
I report di utilizzo mostrano dati diversi a seconda del fuso orario del client. Un cliente in Europa vede dati diversi rispetto a un cliente negli USA per lo stesso periodo di billing.

## Passaggi per Riprodurre
1. Creare record di utilizzo alle 23:00 UTC del 31 gennaio
2. Query per utilizzo di gennaio da un client in UTC+8
3. Il record viene incluso o escluso a seconda dell'interpretazione del timezone

## Comportamento Atteso
Le query per periodo dovrebbero usare UTC come standard e convertire appropriatamente.

## Comportamento Attuale
`UsageController` accetta parametri `DateTime` senza specificare timezone.

## File Coinvolti
- `src/CloudTenant.Api/Controllers/UsageController.cs`
- `src/CloudTenant.Application/Services/UsageService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
I parametri `periodStart` e `periodEnd` arrivano come `DateTime`. L'API non specifica se devono essere in UTC.
</details>

<details>
<summary>Hint 2</summary>
Usa `DateTimeOffset` o aggiungi un parametro `timezone`. Documenta chiaramente che le date devono essere in UTC.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// UsageController.cs
[HttpGet]
public async Task<ActionResult<UsageDto>> GetUsage(
    [FromQuery] string usageType,
    [FromQuery] DateTimeOffset periodStart, // Cambiato da DateTime
    [FromQuery] DateTimeOffset periodEnd,   // a DateTimeOffset
    CancellationToken cancellationToken)
{
    // DateTimeOffset include informazioni timezone
    var usage = await _usageService.GetUsageAsync(
        usageType,
        periodStart.UtcDateTime, // Converti in UTC
        periodEnd.UtcDateTime,
        cancellationToken);

    return Ok(usage);
}

// Oppure con timezone esplicito
[HttpGet("v2")]
public async Task<ActionResult<UsageDto>> GetUsageV2(
    [FromQuery] string usageType,
    [FromQuery] DateTime periodStart,
    [FromQuery] DateTime periodEnd,
    [FromQuery] string timezone = "UTC", // Default UTC
    CancellationToken cancellationToken)
{
    var tz = TimeZoneInfo.FindSystemTimeZoneById(timezone);
    var startUtc = TimeZoneInfo.ConvertTimeToUtc(periodStart, tz);
    var endUtc = TimeZoneInfo.ConvertTimeToUtc(periodEnd, tz);

    var usage = await _usageService.GetUsageAsync(usageType, startUtc, endUtc, cancellationToken);
    return Ok(usage);
}
```

</details>

## Concetti di Apprendimento
- DateTimeOffset vs DateTime in APIs
- Timezone-aware query design
- API contract clarity
- Internationalization considerations

## Risorse Utili
- [DateTimeOffset](https://docs.microsoft.com/en-us/dotnet/api/system.datetimeoffset)
- [Working with timezones](https://devblogs.microsoft.com/dotnet/date-time-and-time-zone-enhancements-in-net-6/)
