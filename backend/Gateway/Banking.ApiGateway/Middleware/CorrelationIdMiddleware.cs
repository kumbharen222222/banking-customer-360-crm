using System.Text.RegularExpressions;
using Serilog.Context;

namespace Banking.ApiGateway.Middleware;

public sealed partial class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";
    private const int MaxLength = 128;

    [GeneratedRegex("^[a-zA-Z0-9._:-]+$")]
    private static partial Regex SafeCorrelationIdRegex();

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName].ToString());
        context.Items[ItemKey] = correlationId;
        context.TraceIdentifier = correlationId;
        context.Request.Headers[HeaderName] = correlationId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty(ItemKey, correlationId))
        {
            await next(context);
        }
    }

    private static string ResolveCorrelationId(string? incoming)
    {
        if (!string.IsNullOrWhiteSpace(incoming) &&
            incoming.Length <= MaxLength &&
            SafeCorrelationIdRegex().IsMatch(incoming))
        {
            return incoming;
        }

        return Guid.NewGuid().ToString("N");
    }
}
