using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Api.Controllers;

/// <summary>
/// Super admin tenant management API
/// </summary>
[ApiController]
[Route("api/admin/[controller]")]
[Authorize(Roles = "PlatformAdmin")]
public class TenantsController : ControllerBase
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<TenantsController> _logger;

    public TenantsController(ZCepDbContext context, ILogger<TenantsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get all tenants (paginated)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] TenantStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Tenants.AsNoTracking();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(t => 
                t.Name.ToLower().Contains(search.ToLower()) ||
                t.Subdomain.ToLower().Contains(search.ToLower()));
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        
        var tenants = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TenantListItem
            {
                Id = t.Id,
                Name = t.Name,
                Subdomain = t.Subdomain,
                Status = t.Status,
                Plan = t.Plan,
                CreatedAt = t.CreatedAt,
                TrialEndsAt = t.TrialEndsAt,
                UserCount = _context.Users.IgnoreQueryFilters().Count(u => u.TenantId == t.Id),
                AssetCount = _context.Assets.IgnoreQueryFilters().Count(a => a.TenantId == t.Id),
                ScanCount = _context.ScanRuns.IgnoreQueryFilters().Count(s => s.TenantId == t.Id)
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items = tenants,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    /// <summary>
    /// Get tenant details
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (tenant == null)
            return NotFound();

        // Get usage stats
        var userCount = await _context.Users.IgnoreQueryFilters().CountAsync(u => u.TenantId == id, cancellationToken);
        var assetCount = await _context.Assets.IgnoreQueryFilters().CountAsync(a => a.TenantId == id, cancellationToken);
        var scanCount = await _context.ScanRuns.IgnoreQueryFilters().CountAsync(s => s.TenantId == id, cancellationToken);
        var findingCount = await _context.Findings.IgnoreQueryFilters().CountAsync(f => f.TenantId == id, cancellationToken);
        
        var subscription = await _context.Subscriptions
            .AsNoTracking()
            .Where(s => s.TenantId == id)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return Ok(new TenantDetails
        {
            Id = tenant.Id,
            Name = tenant.Name,
            Subdomain = tenant.Subdomain,
            CustomDomain = tenant.CustomDomain,
            LogoUrl = tenant.LogoUrl,
            Status = tenant.Status,
            Plan = tenant.Plan,
            TrialEndsAt = tenant.TrialEndsAt,
            MaxAssets = tenant.MaxAssets,
            MaxScansPerMonth = tenant.MaxScansPerMonth,
            MaxUsers = tenant.MaxUsers,
            BillingEmail = tenant.BillingEmail,
            Timezone = tenant.Timezone,
            CreatedAt = tenant.CreatedAt,
            Usage = new TenantUsage
            {
                UserCount = userCount,
                AssetCount = assetCount,
                ScanCount = scanCount,
                FindingCount = findingCount
            },
            Subscription = subscription != null ? new SubscriptionInfo
            {
                Plan = subscription.Plan,
                Status = subscription.Status,
                CurrentPeriodStart = subscription.CurrentPeriodStart,
                CurrentPeriodEnd = subscription.CurrentPeriodEnd,
                PriceInCents = subscription.PriceInCents,
                Currency = subscription.Currency
            } : null
        });
    }

    /// <summary>
    /// Update tenant status (suspend, activate, etc.)
    /// </summary>
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateTenantStatusRequest request, CancellationToken cancellationToken)
    {
        var tenant = await _context.Tenants.FindAsync(new object[] { id }, cancellationToken);
        if (tenant == null)
            return NotFound();

        var oldStatus = tenant.Status;
        tenant.Status = request.Status;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Tenant {TenantId} status changed from {OldStatus} to {NewStatus}", 
            id, oldStatus, request.Status);

        return Ok(new { message = "Status updated", oldStatus, newStatus = request.Status });
    }

    /// <summary>
    /// Update tenant plan and limits
    /// </summary>
    [HttpPatch("{id}/plan")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] UpdateTenantPlanRequest request, CancellationToken cancellationToken)
    {
        var tenant = await _context.Tenants.FindAsync(new object[] { id }, cancellationToken);
        if (tenant == null)
            return NotFound();

        tenant.Plan = request.Plan;
        
        // Update limits based on plan
        switch (request.Plan)
        {
            case TenantPlan.Free:
                tenant.MaxAssets = 5;
                tenant.MaxScansPerMonth = 10;
                tenant.MaxUsers = 2;
                break;
            case TenantPlan.Starter:
                tenant.MaxAssets = 25;
                tenant.MaxScansPerMonth = 50;
                tenant.MaxUsers = 5;
                break;
            case TenantPlan.Pro:
                tenant.MaxAssets = 100;
                tenant.MaxScansPerMonth = int.MaxValue;
                tenant.MaxUsers = 20;
                break;
            case TenantPlan.Enterprise:
                tenant.MaxAssets = int.MaxValue;
                tenant.MaxScansPerMonth = int.MaxValue;
                tenant.MaxUsers = int.MaxValue;
                break;
        }

        // Override with custom limits if provided
        if (request.MaxAssets.HasValue) tenant.MaxAssets = request.MaxAssets.Value;
        if (request.MaxScansPerMonth.HasValue) tenant.MaxScansPerMonth = request.MaxScansPerMonth.Value;
        if (request.MaxUsers.HasValue) tenant.MaxUsers = request.MaxUsers.Value;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Tenant {TenantId} plan changed to {Plan}", id, request.Plan);

        return Ok(new { message = "Plan updated", plan = request.Plan });
    }

    /// <summary>
    /// Get tenant SSO configuration
    /// </summary>
    [HttpGet("{id}/sso")]
    public async Task<IActionResult> GetSSOConfig(Guid id, CancellationToken cancellationToken)
    {
        var config = await _context.TenantSSOConfigs
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.TenantId == id, cancellationToken);

        if (config == null)
            return NotFound(new { message = "SSO configuration not found" });

        return Ok(new TenantSSOConfigDto
        {
            TenantId = config.TenantId,
            ProviderType = config.ProviderType,
            DisplayName = config.DisplayName,
            Authority = config.Authority,
            ClientId = config.ClientId,
            ClientSecret = config.ClientSecret, // Consider masking this?
            MetadataUrl = config.MetadataUrl,
            AuthorizationEndpoint = config.AuthorizationEndpoint,
            TokenEndpoint = config.TokenEndpoint,
            UserInfoEndpoint = config.UserInfoEndpoint,
            Scope = config.Scope,
            AllowedEmailDomains = config.AllowedEmailDomains,
            LogoutEndpoint = config.LogoutEndpoint,
            IsActive = config.IsActive
        });
    }

    /// <summary>
    /// Update or create tenant SSO configuration
    /// </summary>
    [HttpPut("{id}/sso")]
    public async Task<IActionResult> UpdateSSOConfig(Guid id, [FromBody] UpdateSSOConfigRequest request, CancellationToken cancellationToken)
    {
        var config = await _context.TenantSSOConfigs
            .IgnoreQueryFilters() // Super admin can manage deleted tenants too properly
            .FirstOrDefaultAsync(c => c.TenantId == id, cancellationToken);

        if (config == null)
        {
            config = new TenantSSOConfig
            {
                TenantId = id,
                ProviderType = request.ProviderType,
                DisplayName = request.DisplayName,
                Authority = request.Authority,
                ClientId = request.ClientId,
                ClientSecret = request.ClientSecret,
                MetadataUrl = request.MetadataUrl,
                AuthorizationEndpoint = request.AuthorizationEndpoint,
                TokenEndpoint = request.TokenEndpoint,
                UserInfoEndpoint = request.UserInfoEndpoint,
                Scope = request.Scope,
                AllowedEmailDomains = request.AllowedEmailDomains,
                LogoutEndpoint = request.LogoutEndpoint,
                IsActive = request.IsActive
            };
            _context.TenantSSOConfigs.Add(config);
        }
        else
        {
            config.ProviderType = request.ProviderType;
            config.DisplayName = request.DisplayName;
            config.Authority = request.Authority;
            config.ClientId = request.ClientId;
            // Only update secret if provided (to allow leaving blank in UI to keep existing)
            if (!string.IsNullOrEmpty(request.ClientSecret))
            {
                config.ClientSecret = request.ClientSecret;
            }
            config.MetadataUrl = request.MetadataUrl;
            config.AuthorizationEndpoint = request.AuthorizationEndpoint;
            config.TokenEndpoint = request.TokenEndpoint;
            config.UserInfoEndpoint = request.UserInfoEndpoint;
            config.Scope = request.Scope;
            config.AllowedEmailDomains = request.AllowedEmailDomains;
            config.LogoutEndpoint = request.LogoutEndpoint;
            config.IsActive = request.IsActive;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "SSO configuration updated" });
    }

    /// <summary>
    /// Get platform-wide statistics
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var totalTenants = await _context.Tenants.CountAsync(cancellationToken);
        var activeTenants = await _context.Tenants.CountAsync(t => t.Status == TenantStatus.Active, cancellationToken);
        var trialTenants = await _context.Tenants.CountAsync(t => t.Status == TenantStatus.Trial, cancellationToken);
        var totalUsers = await _context.Users.IgnoreQueryFilters().CountAsync(cancellationToken);
        var totalAssets = await _context.Assets.IgnoreQueryFilters().CountAsync(cancellationToken);
        var totalScans = await _context.ScanRuns.IgnoreQueryFilters().CountAsync(cancellationToken);
        var totalFindings = await _context.Findings.IgnoreQueryFilters().CountAsync(cancellationToken);

        var planDistribution = await _context.Tenants
            .GroupBy(t => t.Plan)
            .Select(g => new { Plan = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var recentTenants = await _context.Tenants
            .OrderByDescending(t => t.CreatedAt)
            .Take(5)
            .Select(t => new { t.Id, t.Name, t.Subdomain, t.CreatedAt })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            totalTenants,
            activeTenants,
            trialTenants,
            suspendedTenants = totalTenants - activeTenants - trialTenants,
            totalUsers,
            totalAssets,
            totalScans,
            totalFindings,
            planDistribution,
            recentTenants
        });
    }
    /// <summary>
    /// Create a new tenant
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTenantRequest request, CancellationToken cancellationToken)
    {
        // 1. Check if subdomain exists
        if (await _context.Tenants.AnyAsync(t => t.Subdomain == request.Subdomain, cancellationToken))
        {
            return BadRequest(new { message = "Subdomain already taken" });
        }

        // 2. Create Tenant
        var tenant = new Tenant
        {
            Name = request.Name,
            Subdomain = request.Subdomain,
            Plan = request.Plan,
            Status = TenantStatus.Active, // Default to Active? Or Trial?
            BillingEmail = request.AdminEmail,
            TrialEndsAt = request.Plan == TenantPlan.Free ? null : DateTime.UtcNow.AddDays(14),
            // Set limits based on plan
            MaxAssets = GetMaxAssetsForPlan(request.Plan),
            MaxScansPerMonth = GetMaxScansForPlan(request.Plan),
            MaxUsers = GetMaxUsersForPlan(request.Plan)
        };

        _context.Tenants.Add(tenant);
        
        // 3. Create Admin User
        // Match AuthService using SHA256 for now 
        using var sha = System.Security.Cryptography.SHA256.Create();
        var passwordHash = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(request.AdminPassword)));

        var adminUser = new User
        {
            Tenant = tenant,
            Email = request.AdminEmail,
            Username = request.AdminEmail, // Use email as username
            DisplayName = "Tenant Admin",
            Role = UserRole.SecurityAdmin,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(adminUser);

        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = tenant.Id }, new { id = tenant.Id, name = tenant.Name });
    }

    private int GetMaxAssetsForPlan(TenantPlan plan) => plan switch
    {
        TenantPlan.Free => 5,
        TenantPlan.Starter => 25,
        TenantPlan.Pro => 100,
        TenantPlan.Enterprise => int.MaxValue,
        _ => 5
    };

    private int GetMaxScansForPlan(TenantPlan plan) => plan switch
    {
        TenantPlan.Free => 10,
        TenantPlan.Starter => 50,
        TenantPlan.Pro => int.MaxValue,
        TenantPlan.Enterprise => int.MaxValue,
        _ => 10
    };

    private int GetMaxUsersForPlan(TenantPlan plan) => plan switch
    {
        TenantPlan.Free => 2,
        TenantPlan.Starter => 5,
        TenantPlan.Pro => 20,
        TenantPlan.Enterprise => int.MaxValue,
        _ => 2
    };

    // ... existing endpoints ...
}

public class CreateTenantRequest
{
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string AdminEmail { get; set; } = string.Empty;
    public string AdminPassword { get; set; } = string.Empty;
    public TenantPlan Plan { get; set; } = TenantPlan.Free;
}

// DTOs
public class TenantListItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public TenantStatus Status { get; set; }
    public TenantPlan Plan { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public int UserCount { get; set; }
    public int AssetCount { get; set; }
    public int ScanCount { get; set; }
}

public class TenantDetails
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string? CustomDomain { get; set; }
    public string? LogoUrl { get; set; }
    public TenantStatus Status { get; set; }
    public TenantPlan Plan { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public int MaxAssets { get; set; }
    public int MaxScansPerMonth { get; set; }
    public int MaxUsers { get; set; }
    public string? BillingEmail { get; set; }
    public string Timezone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public TenantUsage? Usage { get; set; }
    public SubscriptionInfo? Subscription { get; set; }
}

public class TenantUsage
{
    public int UserCount { get; set; }
    public int AssetCount { get; set; }
    public int ScanCount { get; set; }
    public int FindingCount { get; set; }
}

public class SubscriptionInfo
{
    public TenantPlan Plan { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public int PriceInCents { get; set; }
    public string Currency { get; set; } = string.Empty;
}

public class UpdateTenantStatusRequest
{
    public TenantStatus Status { get; set; }
}

public class UpdateTenantPlanRequest
{
    public TenantPlan Plan { get; set; }
    public int? MaxAssets { get; set; }
    public int? MaxScansPerMonth { get; set; }
    public int? MaxUsers { get; set; }
}

public class TenantSSOConfigDto
{
    public Guid TenantId { get; set; }
    public string ProviderType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string? MetadataUrl { get; set; }
    public string? AuthorizationEndpoint { get; set; }
    public string? TokenEndpoint { get; set; }
    public string? UserInfoEndpoint { get; set; }
    public string? Scope { get; set; }
    public string? AllowedEmailDomains { get; set; }
    public string? LogoutEndpoint { get; set; }
    public bool IsActive { get; set; }
}

public class UpdateSSOConfigRequest
{
    public string ProviderType { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string? ClientSecret { get; set; }
    public string? MetadataUrl { get; set; }
    public string? AuthorizationEndpoint { get; set; }
    public string? TokenEndpoint { get; set; }
    public string? UserInfoEndpoint { get; set; }
    public string? Scope { get; set; }
    public string? AllowedEmailDomains { get; set; }
    public string? LogoutEndpoint { get; set; }
    public bool IsActive { get; set; }
}
