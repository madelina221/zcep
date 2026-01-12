namespace ZCEP.Domain.Common;

/// <summary>
/// Base entity with common audit fields
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Entity that can be soft-deleted
/// </summary>
public abstract class SoftDeletableEntity : BaseEntity
{
    public bool IsActive { get; set; } = true;
}
