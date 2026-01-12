using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;
using ZCEP.Application.Interfaces;

namespace ZCEP.Api.Middleware;

/// <summary>
/// Rate limiting middleware with tenant-aware limits
/// </summary>
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly IMemoryCache _cache;
    
    // Default limits
    private const int DefaultRequestsPerMinute = 60;
    private const int AuthenticatedRequestsPerMinute = 120;
    private const int ProPlanRequestsPerMinute = 300;
    private const int EnterprisePlanRequestsPerMinute = 1000;

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger,
        IMemoryCache cache)
    {
        _next = next;
        _logger = logger;
        _cache = cache;
    }

    public async Task InvokeAsync(HttpContext context, ITenantService tenantService)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";
        
        // Skip rate limiting for certain paths
        if (ShouldSkipRateLimiting(path))
        {
            await _next(context);
            return;
        }

        var clientKey = GetClientKey(context, tenantService);
        var limit = GetRateLimit(context, tenantService);
        
        if (!CheckRateLimit(clientKey, limit))
        {
            _logger.LogWarning("Rate limit exceeded for {ClientKey}", clientKey);
            
            context.Response.StatusCode = 429;
            context.Response.Headers["Retry-After"] = "60";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Rate limit exceeded",
                message = "Too many requests. Please try again later.",
                retryAfter = 60
            });
            return;
        }

        await _next(context);
    }

    private bool ShouldSkipRateLimiting(string path)
    {
        return path.StartsWith("/health") ||
               path.StartsWith("/swagger") ||
               path.StartsWith("/hangfire");
    }

    private string GetClientKey(HttpContext context, ITenantService tenantService)
    {
        // Use tenant ID if available
        var tenantId = tenantService.GetCurrentTenantId();
        if (tenantId.HasValue)
        {
            var userId = context.User.FindFirst("sub")?.Value ?? "anonymous";
            return $"tenant:{tenantId}:user:{userId}";
        }

        // Fall back to IP address
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"ip:{ipAddress}";
    }

    private int GetRateLimit(HttpContext context, ITenantService tenantService)
    {
        var tenant = tenantService.GetCurrentTenant();
        if (tenant == null)
            return DefaultRequestsPerMinute;

        return tenant.Plan switch
        {
            Domain.Enums.TenantPlan.Enterprise => EnterprisePlanRequestsPerMinute,
            Domain.Enums.TenantPlan.Pro => ProPlanRequestsPerMinute,
            Domain.Enums.TenantPlan.Starter => AuthenticatedRequestsPerMinute,
            _ => DefaultRequestsPerMinute
        };
    }

    private bool CheckRateLimit(string clientKey, int limit)
    {
        var cacheKey = $"ratelimit:{clientKey}";
        var now = DateTime.UtcNow;
        var windowStart = now.AddMinutes(-1);

        var requests = _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
            return new ConcurrentQueue<DateTime>();
        }) ?? new ConcurrentQueue<DateTime>();

        // Remove old requests
        while (requests.TryPeek(out var oldest) && oldest < windowStart)
        {
            requests.TryDequeue(out _);
        }

        // Check limit
        if (requests.Count >= limit)
            return false;

        // Add current request
        requests.Enqueue(now);
        _cache.Set(cacheKey, requests, TimeSpan.FromMinutes(2));

        return true;
    }
}

/// <summary>
/// Extension methods for RateLimitingMiddleware
/// </summary>
public static class RateLimitingMiddlewareExtensions
{
    public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder app)
    {
        return app.UseMiddleware<RateLimitingMiddleware>();
    }
}
