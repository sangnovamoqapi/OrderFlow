using OrderFlow.Api.Services;
using System.Diagnostics;

namespace OrderFlow.Api.Middleware
{

    // Conventional middleware: constructed ONCE (Singleton-like)
    public sealed class CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        private const string HeaderName = "X-Correlation-Id";

        public async Task InvokeAsync(HttpContext context, 
        RequestTracker requestTracker)
        {
            var correlationId = context.Request.Headers[HeaderName].FirstOrDefault()
                ?? Guid.NewGuid().ToString("N");

            context.TraceIdentifier = correlationId;

            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = correlationId;
                return Task.CompletedTask;
            });

            var start = Stopwatch.GetTimestamp();
            await next(context);

            logger.LogInformation(
                "[{CorrelationId}] {Method} {Path} -> {StatusCode} ({ElapsedMs:0.0}ms)",
                correlationId,
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }
}