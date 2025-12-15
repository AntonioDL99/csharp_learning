using CloudTenant.Domain.Exceptions;
using System.Net;
using System.Text.Json;

namespace CloudTenant.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var statusCode = HttpStatusCode.InternalServerError;
        var errorCode = "INTERNAL_ERROR";
        var message = "An unexpected error occurred";

        switch (exception)
        {
            case DomainException domainEx:
                statusCode = GetStatusCodeForDomainException(domainEx);
                errorCode = domainEx.Code;
                message = domainEx.Message;
                break;

            case UnauthorizedAccessException:
                statusCode = HttpStatusCode.Unauthorized;
                errorCode = "UNAUTHORIZED";
                message = "Access denied";
                break;

            case ArgumentException argEx:
                statusCode = HttpStatusCode.BadRequest;
                errorCode = "BAD_REQUEST";
                message = argEx.Message;
                break;

            default:
                // BUG #25: Error handling incomplete - sensitive info might leak
                _logger.LogError(exception, "Unhandled exception");
                // In production, don't expose exception details
                // BUG: This still exposes internal error details in some cases
                break;
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var response = new
        {
            error = errorCode,
            message = message,
            // BUG #25: Stack trace exposed in error response
            details = exception.StackTrace // Should not be included in production
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }

    private static HttpStatusCode GetStatusCodeForDomainException(DomainException exception)
    {
        return exception.Code switch
        {
            "TENANT_NOT_FOUND" => HttpStatusCode.NotFound,
            "USER_NOT_FOUND" => HttpStatusCode.NotFound,
            "PROJECT_NOT_FOUND" => HttpStatusCode.NotFound,
            "TENANT_LIMIT_EXCEEDED" => HttpStatusCode.PaymentRequired,
            "UNAUTHORIZED_TENANT_ACCESS" => HttpStatusCode.Forbidden,
            "CONCURRENCY_CONFLICT" => HttpStatusCode.Conflict,
            _ => HttpStatusCode.BadRequest
        };
    }
}
