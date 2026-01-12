using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Service for managing subscriptions and billing
/// </summary>
public interface ISubscriptionService
{
    Task<Subscription?> GetCurrentSubscriptionAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Subscription> CreateTrialSubscriptionAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<Subscription> UpgradePlanAsync(Guid tenantId, TenantPlan newPlan, CancellationToken cancellationToken = default);
    Task<bool> CancelSubscriptionAsync(Guid tenantId, string? reason = null, CancellationToken cancellationToken = default);
    Task<UsageStats> GetUsageStatsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<bool> CheckQuotaAsync(Guid tenantId, QuotaType quotaType, CancellationToken cancellationToken = default);
    Task RecordUsageAsync(Guid tenantId, QuotaType quotaType, int count = 1, CancellationToken cancellationToken = default);
}

public enum QuotaType
{
    Asset,
    Scan,
    User
}

public class UsageStats
{
    public int AssetCount { get; set; }
    public int AssetLimit { get; set; }
    public int ScansThisMonth { get; set; }
    public int ScanLimit { get; set; }
    public int UserCount { get; set; }
    public int UserLimit { get; set; }
    public decimal UsagePercentage => CalculateUsagePercentage();
    
    private decimal CalculateUsagePercentage()
    {
        var percentages = new List<decimal>();
        if (AssetLimit > 0) percentages.Add((decimal)AssetCount / AssetLimit * 100);
        if (ScanLimit > 0) percentages.Add((decimal)ScansThisMonth / ScanLimit * 100);
        if (UserLimit > 0) percentages.Add((decimal)UserCount / UserLimit * 100);
        return percentages.Any() ? percentages.Max() : 0;
    }
}

public class SubscriptionService : ISubscriptionService
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(ZCepDbContext context, ILogger<SubscriptionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Subscription?> GetCurrentSubscriptionAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        return await _context.Subscriptions
            .AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Subscription> CreateTrialSubscriptionAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var trialEnd = DateTime.UtcNow.AddDays(14);
        
        var subscription = new Subscription
        {
            TenantId = tenantId,
            Plan = TenantPlan.Free,
            Status = SubscriptionStatus.Trialing,
            StartDate = DateTime.UtcNow,
            CurrentPeriodStart = DateTime.UtcNow,
            CurrentPeriodEnd = trialEnd,
            TrialEndsAt = trialEnd,
            PriceInCents = 0,
            Currency = "TRY"
        };

        _context.Subscriptions.Add(subscription);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created trial subscription for tenant {TenantId}", tenantId);
        return subscription;
    }

    public async Task<Subscription> UpgradePlanAsync(Guid tenantId, TenantPlan newPlan, CancellationToken cancellationToken = default)
    {
        var tenant = await _context.Tenants.FindAsync(new object[] { tenantId }, cancellationToken);
        if (tenant == null)
            throw new InvalidOperationException("Tenant not found");

        var currentSubscription = await GetCurrentSubscriptionAsync(tenantId, cancellationToken);
        
        // Update tenant plan and limits
        tenant.Plan = newPlan;
        UpdateTenantLimits(tenant, newPlan);

        // Create new subscription record
        var newSubscription = new Subscription
        {
            TenantId = tenantId,
            Plan = newPlan,
            Status = SubscriptionStatus.Active,
            StartDate = DateTime.UtcNow,
            CurrentPeriodStart = DateTime.UtcNow,
            CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1),
            PriceInCents = GetPlanPriceInCents(newPlan),
            Currency = "TRY",
            AutoRenew = true
        };

        // Cancel old subscription if exists
        if (currentSubscription != null)
        {
            currentSubscription.Status = SubscriptionStatus.Cancelled;
            currentSubscription.CancelledAt = DateTime.UtcNow;
            currentSubscription.CancellationReason = $"Upgraded to {newPlan}";
        }

        _context.Subscriptions.Add(newSubscription);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Tenant {TenantId} upgraded to {Plan}", tenantId, newPlan);
        return newSubscription;
    }

    public async Task<bool> CancelSubscriptionAsync(Guid tenantId, string? reason = null, CancellationToken cancellationToken = default)
    {
        var subscription = await _context.Subscriptions
            .Where(s => s.TenantId == tenantId && s.Status == SubscriptionStatus.Active)
            .FirstOrDefaultAsync(cancellationToken);

        if (subscription == null)
            return false;

        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.CancelledAt = DateTime.UtcNow;
        subscription.CancellationReason = reason;
        subscription.AutoRenew = false;

        // Downgrade tenant to free plan
        var tenant = await _context.Tenants.FindAsync(new object[] { tenantId }, cancellationToken);
        if (tenant != null)
        {
            tenant.Plan = TenantPlan.Free;
            tenant.Status = TenantStatus.Active;
            UpdateTenantLimits(tenant, TenantPlan.Free);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Subscription cancelled for tenant {TenantId}: {Reason}", tenantId, reason);
        return true;
    }

    public async Task<UsageStats> GetUsageStatsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
            throw new InvalidOperationException("Tenant not found");

        var assetCount = await _context.Assets
            .IgnoreQueryFilters()
            .CountAsync(a => a.TenantId == tenantId && a.IsActive, cancellationToken);

        var userCount = await _context.Users
            .IgnoreQueryFilters()
            .CountAsync(u => u.TenantId == tenantId && u.IsActive, cancellationToken);

        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var scansThisMonth = await _context.ScanRuns
            .IgnoreQueryFilters()
            .CountAsync(s => s.TenantId == tenantId && s.CreatedAt >= startOfMonth, cancellationToken);

        return new UsageStats
        {
            AssetCount = assetCount,
            AssetLimit = tenant.MaxAssets,
            ScansThisMonth = scansThisMonth,
            ScanLimit = tenant.MaxScansPerMonth,
            UserCount = userCount,
            UserLimit = tenant.MaxUsers
        };
    }

    public async Task<bool> CheckQuotaAsync(Guid tenantId, QuotaType quotaType, CancellationToken cancellationToken = default)
    {
        var stats = await GetUsageStatsAsync(tenantId, cancellationToken);

        return quotaType switch
        {
            QuotaType.Asset => stats.AssetLimit == int.MaxValue || stats.AssetCount < stats.AssetLimit,
            QuotaType.Scan => stats.ScanLimit == int.MaxValue || stats.ScansThisMonth < stats.ScanLimit,
            QuotaType.User => stats.UserLimit == int.MaxValue || stats.UserCount < stats.UserLimit,
            _ => false
        };
    }

    public async Task RecordUsageAsync(Guid tenantId, QuotaType quotaType, int count = 1, CancellationToken cancellationToken = default)
    {
        // In a real implementation, this would record to a usage tracking table
        // For now, we just log it
        _logger.LogDebug("Usage recorded for tenant {TenantId}: {QuotaType} x {Count}", 
            tenantId, quotaType, count);
        await Task.CompletedTask;
    }

    private void UpdateTenantLimits(Tenant tenant, TenantPlan plan)
    {
        switch (plan)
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
    }

    private int GetPlanPriceInCents(TenantPlan plan)
    {
        return plan switch
        {
            TenantPlan.Free => 0,
            TenantPlan.Starter => 9900,      // 99 TL
            TenantPlan.Pro => 29900,         // 299 TL
            TenantPlan.Enterprise => 99900,  // 999 TL (or custom)
            _ => 0
        };
    }
}
