using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace PractitionerService.Api.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> _logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Unhandled exception occurred while processing {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        var (statusCode, code, diagnostics) = exception switch
        {
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "conflict",
                "The record was modified by another request. Please refresh and try again."
            ),

            DbUpdateException => (
                StatusCodes.Status409Conflict,
                "duplicate",
                "Database constraint violation (possible duplicate record)."
            ),

            _ => (
                StatusCodes.Status500InternalServerError,
                "exception",
                "An unexpected internal server error occured."
            )
        };

        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/fhir+json";

        var operationOutcome = new
        {
            resourceType = "OperationOutcome",
            issue = new[]
            {
                new { severity = "error", code, diagnostics }
            }
        };

        await httpContext.Response.WriteAsJsonAsync(operationOutcome, cancellationToken);
        return true;
    }
}