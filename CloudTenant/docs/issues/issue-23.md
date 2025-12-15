# Issue #23: Missing Rate Limiting

## Categoria
`Security` - P1 (Data Loss Risk)

## Difficoltà
⭐⭐⭐

## Tempo Stimato
30-40 minuti

## Descrizione del Problema
L'endpoint di login non ha rate limiting, permettendo attacchi brute-force. Un attaccante può provare migliaia di password al secondo senza essere bloccato.

## Passaggi per Riprodurre
1. Scrivere uno script che chiama POST /api/users/login
2. Eseguire 1000 richieste al secondo con password diverse
3. Nessun blocco o rallentamento viene applicato

## Comportamento Atteso
Dopo N tentativi falliti, l'IP/account dovrebbe essere temporaneamente bloccato.

## Comportamento Attuale
Nessun middleware di rate limiting è configurato.

## File Coinvolti
- `src/CloudTenant.Api/Program.cs`
- `src/CloudTenant.Api/Controllers/UsersController.cs`

## Hints (Spoiler - Non leggere subito!)
<details>
<summary>Hint 1</summary>
Cerca "rate limit" in Program.cs. È configurato?
</details>

<details>
<summary>Hint 2</summary>
.NET 7+ ha rate limiting built-in. Aggiungi `builder.Services.AddRateLimiter()` e `app.UseRateLimiter()`.
</details>

<details>
<summary>Soluzione</summary>

```csharp
// Program.cs
using System.Threading.RateLimiting;

builder.Services.AddRateLimiter(options =>
{
    // Rate limit globale
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1)
            }));

    // Policy specifica per login (più restrittiva)
    options.AddFixedWindowLimiter("login", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromMinutes(5);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// ... other config ...

app.UseRateLimiter();

// UsersController.cs
[HttpPost("login")]
[EnableRateLimiting("login")]
public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
{
    // ... login logic ...
}
```

</details>

## Concetti di Apprendimento
- Rate limiting e throttling
- Brute-force attack prevention
- ASP.NET Core rate limiting middleware
- Account lockout policies

## Risorse Utili
- [ASP.NET Core Rate Limiting](https://docs.microsoft.com/en-us/aspnet/core/performance/rate-limit)
- [OWASP Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
