using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Service for managing tenant context in multi-tenant environment
/// </summary>
public class TenantService : ITenantService
{
    private readonly ZCepDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<TenantService> _logger;
    private Tenant? _currentTenant;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public TenantService(
        ZCepDbContext context,
        IMemoryCache cache,
        ILogger<TenantService> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public Tenant? GetCurrentTenant() => _currentTenant;
    
    public Guid? GetCurrentTenantId() => _currentTenant?.Id;

    public void SetCurrentTenant(Tenant tenant)
    {
        _currentTenant = tenant;
        _context.SetTenant(tenant.Id);
        _logger.LogDebug("Tenant context set to {TenantId} ({TenantName})", tenant.Id, tenant.Name);
    }

    public async Task<Tenant?> GetTenantBySubdomainAsync(string subdomain, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"tenant:subdomain:{subdomain.ToLowerInvariant()}";
        
        if (_cache.TryGetValue(cacheKey, out Tenant? cachedTenant))
        {
            return cachedTenant;
        }

        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Subdomain.ToLower() == subdomain.ToLower(), cancellationToken);

        if (tenant != null)
        {
            _cache.Set(cacheKey, tenant, CacheDuration);
        }

        return tenant;
    }

    public async Task<Tenant?> GetTenantByCustomDomainAsync(string domain, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"tenant:domain:{domain.ToLowerInvariant()}";
        
        if (_cache.TryGetValue(cacheKey, out Tenant? cachedTenant))
        {
            return cachedTenant;
        }

        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.CustomDomain != null && t.CustomDomain.ToLower() == domain.ToLower(), cancellationToken);

        if (tenant != null)
        {
            _cache.Set(cacheKey, tenant, CacheDuration);
        }

        return tenant;
    }

    public async Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"tenant:id:{tenantId}";
        
        if (_cache.TryGetValue(cacheKey, out Tenant? cachedTenant))
        {
            return cachedTenant;
        }

        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant != null)
        {
            _cache.Set(cacheKey, tenant, CacheDuration);
        }

        return tenant;
    }

    public async Task<bool> CanAddAssetAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await GetTenantByIdAsync(tenantId, cancellationToken);
        if (tenant == null) return false;

        // Enterprise plan has unlimited assets
        if (tenant.Plan == TenantPlan.Enterprise) return true;

        var currentAssetCount = await _context.Assets
            .IgnoreQueryFilters()
            .CountAsync(a => a.TenantId == tenantId && a.IsActive, cancellationToken);

        return currentAssetCount < tenant.MaxAssets;
    }

    public async Task<bool> CanPerformScanAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await GetTenantByIdAsync(tenantId, cancellationToken);
        if (tenant == null) return false;

        // Enterprise and Pro plans have unlimited scans
        if (tenant.Plan == TenantPlan.Enterprise || tenant.Plan == TenantPlan.Pro) return true;

        // Count scans this month
        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var scansThisMonth = await _context.ScanRuns
            .IgnoreQueryFilters()
            .CountAsync(s => s.TenantId == tenantId && s.CreatedAt >= startOfMonth, cancellationToken);

        return scansThisMonth < tenant.MaxScansPerMonth;
    }

    public async Task<bool> CanAddUserAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await GetTenantByIdAsync(tenantId, cancellationToken);
        if (tenant == null) return false;

        // Enterprise plan has unlimited users
        if (tenant.Plan == TenantPlan.Enterprise) return true;

        var currentUserCount = await _context.Users
            .IgnoreQueryFilters()
            .CountAsync(u => u.TenantId == tenantId && u.IsActive, cancellationToken);

        return currentUserCount < tenant.MaxUsers;
    }
}
