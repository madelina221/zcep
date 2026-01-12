using ZCEP.Application.Interfaces;
using ZCEP.Domain.Enums;

namespace ZCEP.Api.Middleware;

/// <summary>
/// Middleware to resolve and set tenant context for each request
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantMiddleware> _logger;

    public TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantService tenantService)
    {
        // Skip tenant resolution for certain paths
        var path = context.Request.Path.Value?.ToLower() ?? "";
        if (ShouldSkipTenantResolution(path))
        {
            await _next(context);
            return;
        }

        var tenant = await ResolveTenantAsync(context, tenantService);

        if (tenant == null)
        {
            // For API calls, return 404 if tenant not found
            if (path.StartsWith("/api/") && !path.StartsWith("/api/auth/") && !path.StartsWith("/api/public/"))
            {
                // Allow requests without tenant for now (backward compatibility)
                // In production, you might want to return 404
                _logger.LogWarning("Request without tenant context: {Path}", path);
            }
        }
        else
        {
            // Check tenant status
            if (tenant.Status == TenantStatus.Suspended)
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsJsonAsync(new { error = "Tenant suspended" });
                return;
            }

            if (tenant.Status == TenantStatus.Cancelled)
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsJsonAsync(new { error = "Tenant cancelled" });
                return;
            }

            // Check trial expiration
            if (tenant.Status == TenantStatus.Trial && tenant.TrialEndsAt.HasValue && tenant.TrialEndsAt < DateTime.UtcNow)
            {
                context.Response.StatusCode = 402;
                await context.Response.WriteAsJsonAsync(new { error = "Trial expired" });
                return;
            }

            tenantService.SetCurrentTenant(tenant);
            context.Items["TenantId"] = tenant.Id;
            context.Items["TenantName"] = tenant.Name;
        }

        await _next(context);
    }

    private bool ShouldSkipTenantResolution(string path)
    {
        // Public endpoints that don't require tenant
        return path.StartsWith("/health") ||
               path.StartsWith("/api/public/") ||
               path.StartsWith("/api/auth/login") ||
               path.StartsWith("/api/auth/register") ||
               path.StartsWith("/api/onboarding") ||
               path.StartsWith("/swagger") ||
               path.StartsWith("/hangfire");
    }

    private async Task<Domain.Entities.Tenant?> ResolveTenantAsync(HttpContext context, ITenantService tenantService)
    {
        // 1. Try X-Tenant-ID header (for API clients)
        if (context.Request.Headers.TryGetValue("X-Tenant-ID", out var tenantIdHeader))
        {
            if (Guid.TryParse(tenantIdHeader, out var tenantId))
            {
                return await tenantService.GetTenantByIdAsync(tenantId);
            }
        }

        // 2. Try X-Tenant-Subdomain header
        if (context.Request.Headers.TryGetValue("X-Tenant-Subdomain", out var subdomainHeader))
        {
            return await tenantService.GetTenantBySubdomainAsync(subdomainHeader!);
        }

        // 3. Try to extract from Host header (subdomain)
        var host = context.Request.Host.Host;
        
        // Check for custom domain first
        if (!host.EndsWith(".zcep.io") && !host.Contains("localhost"))
        {
            return await tenantService.GetTenantByCustomDomainAsync(host);
        }

        // Extract subdomain (e.g., "acme" from "acme.zcep.io")
        if (host.EndsWith(".zcep.io"))
        {
            var subdomain = host.Replace(".zcep.io", "");
            if (!string.IsNullOrEmpty(subdomain) && subdomain != "www" && subdomain != "app")
            {
                return await tenantService.GetTenantBySubdomainAsync(subdomain);
            }
        }

        // 4. For localhost/development, check JWT claims for tenant
        var tenantClaim = context.User?.FindFirst("tenant_id")?.Value;
        if (Guid.TryParse(tenantClaim, out var claimTenantId))
        {
            return await tenantService.GetTenantByIdAsync(claimTenantId);
        }

        return null;
    }
}

/// <summary>
/// Extension methods for TenantMiddleware
/// </summary>
public static class TenantMiddlewareExtensions
{
    public static IApplicationBuilder UseTenantMiddleware(this IApplicationBuilder app)
    {
        return app.UseMiddleware<TenantMiddleware>();
    }
}
