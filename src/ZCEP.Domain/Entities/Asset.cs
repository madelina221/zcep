using System.Net;
using System.Text.Json;
using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Represents a scannable asset in the inventory
/// </summary>
public class Asset : SoftDeletableEntity
{
    // Multi-tenancy
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    
    public string Hostname { get; set; } = string.Empty;
    public IPAddress? IpAddress { get; set; }
    public AssetType AssetType { get; set; }
    public EnvironmentType Environment { get; set; }
    
    // Ownership
    public string OwnerUnit { get; set; } = string.Empty;
    public string? OwnerTeam { get; set; }
    public string OwnerEmail { get; set; } = string.Empty;
    
    // Classification
    public CriticalityLevel Criticality { get; set; }
    public bool InternetExposed { get; set; }
    // Authentication / Repository
    public bool AuthRequired { get; set; }
    public string? RepositoryUrl { get; set; }
    public string? BranchName { get; set; }
    
    // Technology stack as JSON
    public JsonDocument? TechnologyStack { get; set; }
    
    // Relationships
    public Guid? ScanProfileId { get; set; }
    public ScanProfile? ScanProfile { get; set; }
    
    public string? CmdbSyncId { get; set; }
    public DateTime? LastScanDate { get; set; }
    public DateTime? NextScheduledScan { get; set; }
    
    public Guid? CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    
    // Navigation
    public ICollection<Finding> Findings { get; set; } = new List<Finding>();
    public ICollection<ScanTarget> ScanTargets { get; set; } = new List<ScanTarget>();
}
