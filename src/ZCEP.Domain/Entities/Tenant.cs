using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Represents a tenant (customer organization) in the multi-tenant SaaS system
/// </summary>
public class Tenant : BaseEntity
{
    /// <summary>
    /// Organization/company name
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Unique subdomain for the tenant (e.g., "acme" for acme.zcep.io)
    /// </summary>
    public string Subdomain { get; set; } = string.Empty;
    
    /// <summary>
    /// Optional custom domain (e.g., security.acme-corp.com)
    /// </summary>
    public string? CustomDomain { get; set; }
    
    /// <summary>
    /// Tenant logo URL
    /// </summary>
    public string? LogoUrl { get; set; }
    
    /// <summary>
    /// Primary brand color (hex)
    /// </summary>
    public string? PrimaryColor { get; set; }
    
    /// <summary>
    /// Tenant status
    /// </summary>
    public TenantStatus Status { get; set; } = TenantStatus.Trial;
    
    /// <summary>
    /// Current subscription plan
    /// </summary>
    public TenantPlan Plan { get; set; } = TenantPlan.Free;
    
    /// <summary>
    /// Trial expiration date
    /// </summary>
    public DateTime? TrialEndsAt { get; set; }
    
    /// <summary>
    /// Maximum number of assets allowed
    /// </summary>
    public int MaxAssets { get; set; } = 5;
    
    /// <summary>
    /// Maximum scans per month
    /// </summary>
    public int MaxScansPerMonth { get; set; } = 10;
    
    /// <summary>
    /// Maximum users allowed
    /// </summary>
    public int MaxUsers { get; set; } = 2;
    
    /// <summary>
    /// Contact email for billing
    /// </summary>
    public string? BillingEmail { get; set; }
    
    /// <summary>
    /// External payment provider customer ID (Stripe, Iyzico, etc.)
    /// </summary>
    public string? ExternalCustomerId { get; set; }
    
    /// <summary>
    /// Timezone for the tenant
    /// </summary>
    public string Timezone { get; set; } = "Europe/Istanbul";
    
    /// <summary>
    /// Whether the tenant data is isolated (for compliance)
    /// </summary>
    public bool DataIsolationEnabled { get; set; } = false;
    
    // Navigation properties
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    public ICollection<ScanRun> ScanRuns { get; set; } = new List<ScanRun>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
