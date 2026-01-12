using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// A single scan execution
/// </summary>
public class ScanRun : BaseEntity
{
    // Multi-tenancy
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    
    public string ScanName { get; set; } = string.Empty;
    public ScannerType ScannerType { get; set; }
    
    public Guid? ScanProfileId { get; set; }
    public ScanProfile? ScanProfile { get; set; }
    
    public ScanTriggerType TriggerType { get; set; }
    
    public Guid? TriggeredById { get; set; }
    public User? TriggeredBy { get; set; }
    
    public ScanStatus Status { get; set; } = ScanStatus.Queued;
    
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    
    public int TargetCount { get; set; }
    public int FindingCount { get; set; }
    public int NewFindingCount { get; set; }
    
    public string? ErrorMessage { get; set; }
    public string? RawOutputPath { get; set; }
    public string? RunnerNode { get; set; }
    
    // Navigation
    public ICollection<ScanTarget> Targets { get; set; } = new List<ScanTarget>();
    public ICollection<Finding> Findings { get; set; } = new List<Finding>();
}
