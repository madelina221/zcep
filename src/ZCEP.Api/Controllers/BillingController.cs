using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

/// <summary>
/// Subscription and billing management
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BillingController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ITenantService _tenantService;
    private readonly ILogger<BillingController> _logger;

    public BillingController(
        ISubscriptionService subscriptionService,
        ITenantService tenantService,
        ILogger<BillingController> logger)
    {
        _subscriptionService = subscriptionService;
        _tenantService = tenantService;
        _logger = logger;
    }

    /// <summary>
    /// Get current subscription for the tenant
    /// </summary>
    [HttpGet("subscription")]
    public async Task<IActionResult> GetSubscription(CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var subscription = await _subscriptionService.GetCurrentSubscriptionAsync(tenantId.Value, cancellationToken);
        
        if (subscription == null)
            return NotFound(new { error = "No subscription found" });

        return Ok(new
        {
            subscription.Id,
            subscription.Plan,
            subscription.Status,
            subscription.StartDate,
            subscription.CurrentPeriodStart,
            subscription.CurrentPeriodEnd,
            subscription.TrialEndsAt,
            PriceFormatted = FormatPrice(subscription.PriceInCents, subscription.Currency),
            subscription.AutoRenew
        });
    }

    /// <summary>
    /// Get usage statistics for the tenant
    /// </summary>
    [HttpGet("usage")]
    public async Task<IActionResult> GetUsage(CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var stats = await _subscriptionService.GetUsageStatsAsync(tenantId.Value, cancellationToken);
        
        return Ok(new
        {
            assets = new { current = stats.AssetCount, limit = FormatLimit(stats.AssetLimit) },
            scans = new { current = stats.ScansThisMonth, limit = FormatLimit(stats.ScanLimit) },
            users = new { current = stats.UserCount, limit = FormatLimit(stats.UserLimit) },
            usagePercentage = Math.Round(stats.UsagePercentage, 1)
        });
    }

    /// <summary>
    /// Upgrade subscription plan
    /// </summary>
    [HttpPost("upgrade")]
    public async Task<IActionResult> UpgradePlan([FromBody] UpgradePlanRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        try
        {
            var subscription = await _subscriptionService.UpgradePlanAsync(tenantId.Value, request.Plan, cancellationToken);
            
            _logger.LogInformation("Tenant {TenantId} upgraded to {Plan}", tenantId.Value, request.Plan);

            return Ok(new
            {
                message = "Plan upgraded successfully",
                newPlan = subscription.Plan,
                subscription.CurrentPeriodStart,
                subscription.CurrentPeriodEnd
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upgrade plan for tenant {TenantId}", tenantId.Value);
            return StatusCode(500, new { error = "Failed to upgrade plan" });
        }
    }

    /// <summary>
    /// Cancel subscription
    /// </summary>
    [HttpPost("cancel")]
    public async Task<IActionResult> CancelSubscription([FromBody] CancelSubscriptionRequest? request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        var result = await _subscriptionService.CancelSubscriptionAsync(
            tenantId.Value, 
            request?.Reason, 
            cancellationToken);

        if (!result)
            return NotFound(new { error = "No active subscription found" });

        return Ok(new { message = "Subscription cancelled. You will be downgraded to Free plan." });
    }

    /// <summary>
    /// Get available plans
    /// </summary>
    [HttpGet("plans")]
    [AllowAnonymous]
    public IActionResult GetPlans()
    {
        var plans = new[]
        {
            new PlanDetails
            {
                Id = TenantPlan.Free,
                Name = "Free",
                Description = "Küçük projeler için",
                MonthlyPrice = 0,
                MaxAssets = 5,
                MaxScansPerMonth = 10,
                MaxUsers = 2,
                Features = new[] { "5 varlık", "10 tarama/ay", "2 kullanıcı", "E-posta desteği" }
            },
            new PlanDetails
            {
                Id = TenantPlan.Starter,
                Name = "Starter",
                Description = "Büyüyen ekipler için",
                MonthlyPrice = 99,
                MaxAssets = 25,
                MaxScansPerMonth = 50,
                MaxUsers = 5,
                Features = new[] { "25 varlık", "50 tarama/ay", "5 kullanıcı", "API erişimi", "Öncelikli destek" }
            },
            new PlanDetails
            {
                Id = TenantPlan.Pro,
                Name = "Pro",
                Description = "Profesyonel ekipler için",
                MonthlyPrice = 299,
                MaxAssets = 100,
                MaxScansPerMonth = -1,
                MaxUsers = 20,
                Features = new[] { "100 varlık", "Sınırsız tarama", "20 kullanıcı", "AI analiz", "SSO entegrasyonu", "7/24 destek" }
            },
            new PlanDetails
            {
                Id = TenantPlan.Enterprise,
                Name = "Enterprise",
                Description = "Büyük organizasyonlar için",
                MonthlyPrice = -1,
                MaxAssets = -1,
                MaxScansPerMonth = -1,
                MaxUsers = -1,
                Features = new[] { "Sınırsız varlık", "Sınırsız tarama", "Sınırsız kullanıcı", "Özel domain", "White-labeling", "Dedike hesap yöneticisi" }
            }
        };

        return Ok(plans);
    }

    /// <summary>
    /// Check if quota is available
    /// </summary>
    [HttpGet("quota/{type}")]
    public async Task<IActionResult> CheckQuota(string type, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.GetCurrentTenantId();
        if (!tenantId.HasValue)
            return BadRequest(new { error = "Tenant context required" });

        if (!Enum.TryParse<QuotaType>(type, true, out var quotaType))
            return BadRequest(new { error = "Invalid quota type. Use: Asset, Scan, User" });

        var available = await _subscriptionService.CheckQuotaAsync(tenantId.Value, quotaType, cancellationToken);
        
        return Ok(new { quotaType = type, available });
    }

    private string FormatPrice(int cents, string currency)
    {
        var amount = cents / 100m;
        return $"{amount:N0} {currency}";
    }

    private object FormatLimit(int limit)
    {
        return limit == int.MaxValue ? "Unlimited" : limit;
    }
}

// DTOs
public class UpgradePlanRequest
{
    public TenantPlan Plan { get; set; }
}

public class CancelSubscriptionRequest
{
    public string? Reason { get; set; }
}

public class PlanDetails
{
    public TenantPlan Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int MonthlyPrice { get; set; }
    public int MaxAssets { get; set; }
    public int MaxScansPerMonth { get; set; }
    public int MaxUsers { get; set; }
    public string[] Features { get; set; } = Array.Empty<string>();
}
