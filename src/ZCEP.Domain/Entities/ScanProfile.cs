using System.Text.Json;
using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Scan configuration profile
/// </summary>
public class ScanProfile : SoftDeletableEntity
{
    // Multi-tenancy
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ScannerType ScannerType { get; set; }
    
    /// <summary>
    /// Scanner-specific configuration as JSON
    /// </summary>
    public JsonDocument ScanPolicy { get; set; } = null!;
    
    public int? RateLimit { get; set; }
    public int? MaxDurationMinutes { get; set; }
    
    /// <summary>
    /// Allowed time windows as JSON array
    /// </summary>
    public JsonDocument? AllowedTimeWindows { get; set; }
    
    public bool RequiresAuth { get; set; }
    public Guid? AuthConfigId { get; set; }
    
    public Guid? CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    
    // Navigation
    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    public ICollection<ScanRun> ScanRuns { get; set; } = new List<ScanRun>();
}
