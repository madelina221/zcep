using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Junction table for scan runs and their target assets
/// </summary>
public class ScanTarget : BaseEntity
{
    public Guid ScanRunId { get; set; }
    public ScanRun ScanRun { get; set; } = null!;
    
    public Guid AssetId { get; set; }
    public Asset Asset { get; set; } = null!;
    
    public string? TargetUrl { get; set; }
    
    public ScanStatus Status { get; set; } = ScanStatus.Queued;
    
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    
    public int FindingCount { get; set; }
}
