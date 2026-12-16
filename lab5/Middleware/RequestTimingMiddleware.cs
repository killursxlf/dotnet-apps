using System.Diagnostics;
using IoTTelemetryLab.Data;

namespace IoTTelemetryLab.Middleware;

public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _logger;

    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, SqlCommandCounter counter)
    {
        var stopwatch = Stopwatch.StartNew();
        var sqlBefore = counter.Count;

        await _next(context);

        stopwatch.Stop();
        _logger.LogInformation(
            "{Method} {Path} -> {StatusCode} за {Elapsed} мс, SQL-команд: {SqlCount}",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            counter.Count - sqlBefore);
    }
}
