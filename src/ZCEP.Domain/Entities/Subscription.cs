using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Represents a subscription for a tenant
/// </summary>
public class Subscription : BaseEntity
{
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    
    /// <summary>
    /// Subscription plan
    /// </summary>
    public TenantPlan Plan { get; set; }
    
    /// <summary>
    /// Subscription status
    /// </summary>
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Trialing;
    
    /// <summary>
    /// Subscription start date
    /// </summary>
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Subscription end date (null for active recurring)
    /// </summary>
    public DateTime? EndDate { get; set; }
    
    /// <summary>
    /// Current billing period start
    /// </summary>
    public DateTime CurrentPeriodStart { get; set; }
    
    /// <summary>
    /// Current billing period end
    /// </summary>
    public DateTime CurrentPeriodEnd { get; set; }
    
    /// <summary>
    /// External subscription ID (Stripe, Iyzico)
    /// </summary>
    public string? ExternalSubscriptionId { get; set; }
    
    /// <summary>
    /// Monthly price in cents/kuruş
    /// </summary>
    public int PriceInCents { get; set; }
    
    /// <summary>
    /// Currency code (TRY, USD, EUR)
    /// </summary>
    public string Currency { get; set; } = "TRY";
    
    /// <summary>
    /// Trial ends at (if in trial)
    /// </summary>
    public DateTime? TrialEndsAt { get; set; }
    
    /// <summary>
    /// Whether subscription auto-renews
    /// </summary>
    public bool AutoRenew { get; set; } = true;
    
    /// <summary>
    /// Cancellation date if cancelled
    /// </summary>
    public DateTime? CancelledAt { get; set; }
    
    /// <summary>
    /// Reason for cancellation
    /// </summary>
    public string? CancellationReason { get; set; }
}
