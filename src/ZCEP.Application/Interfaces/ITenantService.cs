using ZCEP.Domain.Entities;

namespace ZCEP.Application.Interfaces;

/// <summary>
/// Service for managing tenant context in multi-tenant environment
/// </summary>
public interface ITenantService
{
    /// <summary>
    /// Get current tenant from request context
    /// </summary>
    Tenant? GetCurrentTenant();
    
    /// <summary>
    /// Get current tenant ID
    /// </summary>
    Guid? GetCurrentTenantId();
    
    /// <summary>
    /// Set current tenant for the request
    /// </summary>
    void SetCurrentTenant(Tenant tenant);
    
    /// <summary>
    /// Resolve tenant from subdomain
    /// </summary>
    Task<Tenant?> GetTenantBySubdomainAsync(string subdomain, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Resolve tenant from custom domain
    /// </summary>
    Task<Tenant?> GetTenantByCustomDomainAsync(string domain, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get tenant by ID
    /// </summary>
    Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Check if tenant has reached asset limit
    /// </summary>
    Task<bool> CanAddAssetAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Check if tenant can perform scan this month
    /// </summary>
    Task<bool> CanPerformScanAsync(Guid tenantId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Check if tenant can add more users
    /// </summary>
    Task<bool> CanAddUserAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
