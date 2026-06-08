using System.Net;
using System.Text.Json;
using FluentValidation;

namespace ERP_Toolkit.Middleware;

// Middleware sits in the HTTP pipeline and wraps every request.
// Without this, unhandled exceptions return ugly 500 errors with stack traces.
// With this, validation errors return clean 400 JSON, not-found returns 404 etc.
// Controllers never need try-catch blocks — this handles everything globally.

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
            await _next(context); // Try to process the request normally
        }
        catch (ValidationException ex)
        {
            // FluentValidation threw this from our ValidationBehavior pipeline
            _logger.LogWarning("Validation failed: {Errors}", ex.Errors);
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";

            var errors = ex.Errors.Select(e => new { e.PropertyName, e.ErrorMessage });
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { errors }));
        }
        catch (ArgumentException ex)
        {
            // Thrown by Domain entity methods (e.g. empty module name)
            _logger.LogWarning("Argument error: {Message}", ex.Message);
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = ex.Message }));
        }
        catch (Exception ex)
        {
            // Anything else — log it, return generic 500
            _logger.LogError(ex, "Unhandled exception occurred.");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "An unexpected error occurred." }));
        }
    }
}