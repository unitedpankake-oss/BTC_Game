using System.Collections.Concurrent;

namespace JanIvanProject.Api.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;

    private static readonly ConcurrentDictionary<string, ClientRequestInfo> _clients = new();
    private const int MaxRequestsPerWindow = 60;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public RateLimitingMiddleware(RequestDelegate next, ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var now = DateTime.UtcNow;

        var info = _clients.AddOrUpdate(
            clientIp,
            _ => new ClientRequestInfo { WindowStart = now, Count = 1 },
            (_, existing) =>
            {
                if (now - existing.WindowStart > Window)
                {
                    return new ClientRequestInfo { WindowStart = now, Count = 1 };
                }
                existing.Count++;
                return existing;
            });

        if (info.Count > MaxRequestsPerWindow)
        {
            _logger.LogWarning("Rate limit exceeded for {ClientIp}", clientIp);
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = "60";
            await context.Response.WriteAsJsonAsync(new
            {
                Message = "Rate limit exceeded. Try again later."
            });
            return;
        }

        await _next(context);
    }

    private class ClientRequestInfo
    {
        public DateTime WindowStart { get; set; }
        public int Count { get; set; }
    }
}
