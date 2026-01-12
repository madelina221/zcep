using System.Net;
using System.Text.Json;
using ZCEP.Domain.Common;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Audit log entry for all system actions
/// </summary>
public class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    
    public JsonDocument? OldValues { get; set; }
    public JsonDocument? NewValues { get; set; }
    
    public IPAddress? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? RequestId { get; set; }
}
