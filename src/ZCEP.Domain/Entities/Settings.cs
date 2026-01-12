using ZCEP.Domain.Enums;

namespace ZCEP.Domain.Entities;

/// <summary>
/// Platform settings for configuring behavior, notifications, and scanning
/// </summary>
public class Settings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // general, notifications, scanning
    public string? Description { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}
