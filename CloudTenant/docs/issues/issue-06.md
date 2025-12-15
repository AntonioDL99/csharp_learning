# Issue #6: Incorrect Proration Calculation Using Float

## Categoria
`Subscription/Billing` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
I clienti si lamentano che gli importi delle fatture pro-rata non corrispondono ai calcoli manuali. La differenza è piccola (centesimi) ma consistente, e per clienti enterprise con alti volumi diventa significativa.

## Passaggi per Riprodurre
1. Creare un tenant con piano Professional ($99.99/mese)
2. Calcolare la prorazione per upgrade a Enterprise il giorno 15 del mese
3. Calcolo manuale: (15/30) * (299.99 - 99.99) = $100.00
4. Calcolo sistema: potrebbe restituire $99.9999847412109 o simile

## Comportamento Atteso
I calcoli monetari devono usare `decimal` per mantenere precisione esatta.

## Comportamento Attuale
Il `BillingService` usa `float` per i calcoli di prorazione, causando errori di precisione floating-point.

## File Coinvolti
- `src/CloudTenant.Application/Services/BillingService.cs`
- `src/CloudTenant.Domain/Entities/Invoice.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca la proprietà `ProrationFactor` nella classe `Invoice`. Di che tipo è?
</details>

<details>
<summary>Hint 2</summary>
Nel metodo `CalculateProrationAsync`, nota i cast a `float` e le operazioni aritmetiche. Float ha solo ~7 cifre di precisione.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// Invoice.cs
public decimal ProrationFactor { get; set; } // Cambiato da float a decimal

// BillingService.cs - CalculateProrationAsync
public async Task<decimal> CalculateProrationAsync(Guid tenantId, string newPlan, CancellationToken cancellationToken = default)
{
    // ... tenant lookup ...

    decimal prorationFactor = (decimal)daysRemaining / (decimal)totalDays;

    // Usa decimal per tutti i calcoli
    decimal creditAmount = prorationFactor * currentPlanRate;
    decimal chargeAmount = prorationFactor * newPlanRate;
    decimal netAmount = chargeAmount - creditAmount;

    // Arrotonda a 2 decimali per valuta
    return Math.Round(netAmount, 2, MidpointRounding.AwayFromZero);
}
```

</details>

## Concetti di Apprendimento
- Differenze tra float, double e decimal in .NET
- Precisione nei calcoli finanziari
- IEEE 754 floating-point representation
- Best practices per gestione valute

## Risorse Utili
- [Decimal vs Double vs Float in C#](https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/floating-point-numeric-types)
- [Money Pattern](https://martinfowler.com/eaaCatalog/money.html)
