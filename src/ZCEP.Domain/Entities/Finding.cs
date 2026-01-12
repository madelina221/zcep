using System.Text.Json;
using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Security finding/vulnerability
/// </summary>
public class Finding : SoftDeletableEntity
{
    // Multi-tenancy
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    
    /// <summary>
    /// SHA256 hash for deduplication
    /// </summary>
    public string FindingHash { get; set; } = string.Empty;
    
    public Guid ScanRunId { get; set; }
    public ScanRun ScanRun { get; set; } = null!;
    
    public Guid AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    
    public ScannerType ScannerType { get; set; }
    
    /// <summary>
    /// CVE ID or scanner-specific ID
    /// </summary>
    public string? VulnerabilityId { get; set; }
    
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    public string? Endpoint { get; set; }
    public string? Parameter { get; set; }
    public string? Method { get; set; }
    
    public FindingSeverity Severity { get; set; }
    public decimal? CvssScore { get; set; }
    public string? CvssVector { get; set; }
    
    /// <summary>
    /// Calculated risk score based on CVSS, criticality, exposure
    /// </summary>
    public decimal? RiskScore { get; set; }
    
    public FindingStatus Status { get; set; } = FindingStatus.New;
    
    public DateTime FirstSeenAt { get; set; } = DateTime.UtcNow;
    public DateTime LastSeenAt { get; set; } = DateTime.UtcNow;
    public int OccurrenceCount { get; set; } = 1;
    
    public string? RemediationHint { get; set; }
    
    /// <summary>
    /// AI analysis results as JSON
    /// </summary>
    public JsonDocument? AiAnalysis { get; set; }
}
