# Issue #25: Error Handling Incomplete - Information Disclosure

## Categoria
`Security` - P2 (Functionality)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
25-35 minuti

## Descrizione del Problema
Le risposte di errore dell'API includono stack traces completi e dettagli interni del sistema. Questo fornisce informazioni utili a un attaccante per comprendere la struttura dell'applicazione.

## Passaggi per Riprodurre
1. Chiamare un endpoint con dati invalidi che causa un'eccezione
2. Osservare la risposta JSON
3. Lo stack trace completo è incluso nella risposta

## Comportamento Atteso
In produzione, le risposte di errore dovrebbero contenere solo messaggi generici. I dettagli dovrebbero essere loggati internamente.

## Comportamento Attuale
`ExceptionHandlingMiddleware` include `exception.StackTrace` nella risposta.

## File Coinvolti
- `src/CloudTenant.Api/Middleware/ExceptionHandlingMiddleware.cs`
- `src/CloudTenant.Api/Controllers/TenantsController.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca dove viene costruita la risposta di errore in `ExceptionHandlingMiddleware`. Cosa viene incluso?
</details>

<details>
<summary>Hint 2</summary>
Il campo `details = exception.StackTrace` espone informazioni sensibili. Rimuovilo in produzione o sostituiscilo con un correlation ID.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// ExceptionHandlingMiddleware.cs
private async Task HandleExceptionAsync(HttpContext context, Exception exception)
{
    var correlationId = Guid.NewGuid().ToString();
    var statusCode = HttpStatusCode.InternalServerError;
    var errorCode = "INTERNAL_ERROR";
    var message = "An unexpected error occurred";

    switch (exception)
    {
        case DomainException domainEx:
            statusCode = GetStatusCodeForDomainException(domainEx);
            errorCode = domainEx.Code;
            message = domainEx.Message;
            // Non loggare come errore - è un'eccezione business attesa
            _logger.LogWarning("Domain exception: {Code} - {Message}", domainEx.Code, domainEx.Message);
            break;

        // ... altri casi ...

        default:
            // Log completo per debugging interno
            _logger.LogError(exception, "Unhandled exception. CorrelationId: {CorrelationId}", correlationId);
            break;
    }

    context.Response.StatusCode = (int)statusCode;
    context.Response.ContentType = "application/json";

    var response = new
    {
        error = errorCode,
        message = message,
        correlationId = correlationId // Invece di stack trace
        // NON includere: details = exception.StackTrace
    };

    // In development, opzionalmente aggiungi più dettagli
    if (_environment.IsDevelopment())
    {
        response = new
        {
            error = errorCode,
            message = message,
            correlationId = correlationId,
            details = exception.ToString() // Solo in development!
        };
    }

    await context.Response.WriteAsync(JsonSerializer.Serialize(response));
}

// TenantsController.cs - validazione
[HttpPost]
public async Task<ActionResult<TenantDto>> Create([FromBody] CreateTenantRequest request, CancellationToken cancellationToken)
{
    // Aggiungi validazione esplicita
    if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200)
    {
        return BadRequest(new { error = "VALIDATION_ERROR", message = "Name is required and must be less than 200 characters" });
    }

    if (!Regex.IsMatch(request.Subdomain, @"^[a-z0-9-]{3,50}$"))
    {
        return BadRequest(new { error = "VALIDATION_ERROR", message = "Subdomain must be 3-50 lowercase alphanumeric characters or hyphens" });
    }

    var tenant = await _tenantService.CreateTenantAsync(request, cancellationToken);
    return CreatedAtAction(nameof(GetById), new { id = tenant.Id }, tenant);
}
```

</details>

## Concetti di Apprendimento
- Information disclosure vulnerabilities
- Error handling best practices
- Correlation IDs for troubleshooting
- Environment-specific behavior

## Risorse Utili
- [OWASP Error Handling](https://owasp.org/www-community/Improper_Error_Handling)
- [ASP.NET Core Error Handling](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/error-handling)
