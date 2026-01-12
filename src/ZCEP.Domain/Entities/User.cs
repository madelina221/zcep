using ZCEP.Domain.Common;
using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// System user (synced from SSO)
/// </summary>
public class User : SoftDeletableEntity
{
    // Multi-tenancy
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
    
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Viewer;
    public string? Department { get; set; }
    public string? SsoId { get; set; }
    
    // Authentication
    public string? PasswordHash { get; set; }
    public string? SsoIdToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    
    // Navigation
    public ICollection<Asset> CreatedAssets { get; set; } = new List<Asset>();
    public ICollection<ScanRun> TriggeredScans { get; set; } = new List<ScanRun>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
