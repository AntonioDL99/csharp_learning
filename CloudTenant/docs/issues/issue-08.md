# Issue #8: Double Charge on Payment Retry

## Categoria
`Subscription/Billing` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐⭐

## Tempo Stimato
40-50 minuti

## Descrizione del Problema
Un cliente ha ricevuto due addebiti per la stessa fattura. Il frontend aveva un bug che causava doppio click, ma il backend avrebbe dovuto prevenire il doppio pagamento usando l'idempotency key.

## Passaggi per Riprodurre
1. Creare una fattura pending
2. Inviare due richieste di pagamento in parallelo con la stessa idempotency key
3. Entrambe le richieste potrebbero processare il pagamento

## Comportamento Atteso
La prima richiesta dovrebbe processare il pagamento, la seconda dovrebbe restituire il risultato della prima (idempotent).

## Comportamento Attuale
Il check dell'idempotency key usa un Dictionary non thread-safe e ha una race condition.

## File Coinvolti
- `src/CloudTenant.Application/Services/BillingService.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca `_processedPayments` nel `BillingService`. È un `Dictionary` statico - è thread-safe?
</details>

<details>
<summary>Hint 2</summary>
Tra `ContainsKey` e l'aggiunta della chiave, un altro thread può fare la stessa operazione. Usa `ConcurrentDictionary.TryAdd` per un check-and-add atomico.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// BillingService.cs
private static readonly ConcurrentDictionary<string, Guid> _processedPayments = new();

public async Task<InvoiceDto> ProcessPaymentAsync(ProcessPaymentRequest request, CancellationToken cancellationToken = default)
{
    // Prova ad aggiungere atomicamente
    var invoiceId = Guid.NewGuid();
    if (!_processedPayments.TryAdd(request.IdempotencyKey, invoiceId))
    {
        // Già processato - restituisci il risultato esistente
        var existingInvoiceId = _processedPayments[request.IdempotencyKey];
        var existing = await GetInvoiceAsync(existingInvoiceId, cancellationToken);
        if (existing != null) return existing;
    }

    try
    {
        // Processa il pagamento
        var invoice = await DoProcessPaymentAsync(request, cancellationToken);
        return MapToDto(invoice);
    }
    catch
    {
        // In caso di errore, rimuovi la chiave per permettere retry
        _processedPayments.TryRemove(request.IdempotencyKey, out _);
        throw;
    }
}
```

</details>

## Concetti di Apprendimento
- Idempotency in API design
- Thread-safe collections in .NET
- ConcurrentDictionary vs Dictionary
- Payment processing best practices

## Risorse Utili
- [Idempotency Keys](https://stripe.com/docs/api/idempotent_requests)
- [ConcurrentDictionary](https://docs.microsoft.com/en-us/dotnet/api/system.collections.concurrent.concurrentdictionary-2)
