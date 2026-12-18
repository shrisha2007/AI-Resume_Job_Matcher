using System.Diagnostics;

namespace ResumeJobMatcher.Middleware;

/// <summary>Custom request logging: method, path, status, duration, user and a correlation id (structured properties).</summary>
public class RequestLoggingMiddleware
{
    public const string CorrelationHeader = "X-Correlation-ID";
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(CorrelationHeader, out var h) && !string.IsNullOrWhiteSpace(h)
            ? h.ToString() : context.TraceIdentifier;
        context.Response.Headers[CorrelationHeader] = correlationId;
        context.Items[CorrelationHeader] = correlationId;

        var sw = Stopwatch.StartNew();
        using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            try
            {
                await _next(context);
            }
            finally
            {
                sw.Stop();
                var level = context.Response.StatusCode >= 500 ? LogLevel.Error
                    : context.Response.StatusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
                _logger.Log(level,
                    "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms (User: {User}, CorrelationId: {CorrelationId})",
                    context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                    sw.ElapsedMilliseconds, context.User.Identity?.Name ?? "anonymous", correlationId);
            }
        }
    }
}
