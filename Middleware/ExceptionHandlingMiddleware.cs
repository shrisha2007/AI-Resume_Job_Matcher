using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ResumeJobMatcher.Middleware;

/// <summary>Central exception handler: logs once, returns ProblemDetails JSON for /api, error page for MVC.</summary>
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
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var status = ex switch
            {
                KeyNotFoundException => StatusCodes.Status404NotFound,
                UnauthorizedAccessException => StatusCodes.Status403Forbidden,
                ArgumentException => StatusCodes.Status400BadRequest,
                FileNotFoundException => StatusCodes.Status404NotFound,
                _ => StatusCodes.Status500InternalServerError
            };

            _logger.LogError(ex, "Unhandled exception on {Method} {Path} -> {Status} (TraceId {TraceId})",
                context.Request.Method, context.Request.Path.Value, status, context.TraceIdentifier);

            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.Clear();
                context.Response.StatusCode = status;
                context.Response.ContentType = "application/problem+json";
                var problem = new ProblemDetails
                {
                    Status = status,
                    Title = status == 500 ? "An unexpected error occurred." : ex.Message,
                    Instance = context.Request.Path
                };
                problem.Extensions["traceId"] = context.TraceIdentifier;
                await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
            }
            else
            {
                context.Response.Redirect($"/Home/Error?code={status}&id={context.TraceIdentifier}");
            }
        }
    }
}
