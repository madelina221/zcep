using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.Interfaces;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Api.Controllers;

/// <summary>
/// Tenant settings and branding management
/// </summary>
[ApiController]
[Route("api/tenant/branding")]
[Authorize]
public class TenantBrandingController : ControllerBase
{
    private readonly ZCepDbContext _context;
    private readonly ITenantService _tenantService;
    private readonly ILogger<TenantBrandingController> _logger;

    public TenantBrandingController(
        ZCepDbContext context,
        ITenantService tenantService,
        ILogger<TenantBrandingController> logger)
    {
        _context = context;
        _tenantService = tenantService;
        _logger = logger;
    }

    /// <summary>
    /// Get tenant branding settings
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetBranding(CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId.Value, cancellationToken);

        if (tenant == null)
            return NotFound();

        return Ok(new TenantBranding
        {
            Name = tenant.Name,
            Subdomain = tenant.Subdomain,
            CustomDomain = tenant.CustomDomain,
            LogoUrl = tenant.LogoUrl,
            PrimaryColor = tenant.PrimaryColor ?? "#3b82f6",
            Timezone = tenant.Timezone
        });
    }

    /// <summary>
    /// Update tenant branding settings
    /// </summary>
    [HttpPatch]
    public async Task<IActionResult> UpdateBranding([FromBody] UpdateBrandingRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var tenant = await _context.Tenants.FindAsync(new object[] { tenantId.Value }, cancellationToken);
        if (tenant == null)
            return NotFound();

        // Update branding fields
        if (!string.IsNullOrEmpty(request.Name))
            tenant.Name = request.Name;
            
        if (!string.IsNullOrEmpty(request.LogoUrl))
            tenant.LogoUrl = request.LogoUrl;
            
        if (!string.IsNullOrEmpty(request.PrimaryColor))
            tenant.PrimaryColor = request.PrimaryColor;
            
        if (!string.IsNullOrEmpty(request.Timezone))
            tenant.Timezone = request.Timezone;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Tenant {TenantId} branding updated", tenantId.Value);

        return Ok(new { message = "Branding updated successfully" });
    }

    /// <summary>
    /// Request custom domain setup
    /// </summary>
    [HttpPost("custom-domain")]
    public async Task<IActionResult> RequestCustomDomain([FromBody] CustomDomainRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var tenant = await _context.Tenants.FindAsync(new object[] { tenantId.Value }, cancellationToken);
        if (tenant == null)
            return NotFound();

        // Check if domain is already in use
        var domainExists = await _context.Tenants
            .AnyAsync(t => t.CustomDomain != null && 
                          t.CustomDomain.ToLower() == request.Domain.ToLower() && 
                          t.Id != tenantId.Value, cancellationToken);

        if (domainExists)
            return Conflict(new { error = "Domain is already in use by another tenant" });

        // In production, this would:
        // 1. Verify domain ownership via DNS TXT record
        // 2. Request SSL certificate from Let's Encrypt
        // 3. Configure reverse proxy

        tenant.CustomDomain = request.Domain.ToLower();
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Custom domain {Domain} configured for tenant {TenantId}", 
            request.Domain, tenantId.Value);

        return Ok(new
        {
            message = "Custom domain configured",
            domain = tenant.CustomDomain,
            verificationRecord = $"zcep-verify={tenantId.Value}",
            instructions = new[]
            {
                $"1. Add a CNAME record pointing {request.Domain} to {tenant.Subdomain}.zcep.io",
                $"2. Add a TXT record with value: zcep-verify={tenantId.Value}",
                "3. Wait for DNS propagation (up to 24 hours)",
                "4. SSL certificate will be automatically provisioned"
            }
        });
    }

    /// <summary>
    /// Remove custom domain
    /// </summary>
    [HttpDelete("custom-domain")]
    public async Task<IActionResult> RemoveCustomDomain(CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var tenant = await _context.Tenants.FindAsync(new object[] { tenantId.Value }, cancellationToken);
        if (tenant == null)
            return NotFound();

        var oldDomain = tenant.CustomDomain;
        tenant.CustomDomain = null;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Custom domain {Domain} removed for tenant {TenantId}", 
            oldDomain, tenantId.Value);

        return Ok(new { message = "Custom domain removed" });
    }

    /// <summary>
    /// Get public branding for a tenant (no auth required)
    /// </summary>
    [HttpGet("/api/public/branding/{subdomain}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicBranding(string subdomain, CancellationToken cancellationToken)
    {
        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Subdomain.ToLower() == subdomain.ToLower(), cancellationToken);

        if (tenant == null)
            return NotFound(new { error = "Tenant not found" });

        return Ok(new
        {
            name = tenant.Name,
            logoUrl = tenant.LogoUrl,
            primaryColor = tenant.PrimaryColor ?? "#3b82f6"
        });
    }
}

// DTOs
public class TenantBranding
{
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string? CustomDomain { get; set; }
    public string? LogoUrl { get; set; }
    public string PrimaryColor { get; set; } = "#3b82f6";
    public string Timezone { get; set; } = "Europe/Istanbul";
}

public class UpdateBrandingRequest
{
    public string? Name { get; set; }
    public string? LogoUrl { get; set; }
    public string? PrimaryColor { get; set; }
    public string? Timezone { get; set; }
}

public class CustomDomainRequest
{
    public string Domain { get; set; } = string.Empty;
}
