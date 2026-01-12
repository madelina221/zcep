using ZCEP.Application.DTOs;
using ZCEP.Domain.Enums;

namespace ZCEP.Application.Interfaces;

/// <summary>
/// Asset management service interface
/// </summary>
public interface IAssetService
{
    Task<AssetDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<AssetDto>> GetAllAsync(AssetFilterParams filter, CancellationToken cancellationToken = default);
    Task<AssetDto> CreateAsync(CreateAssetDto dto, Guid userId, CancellationToken cancellationToken = default);
    Task<AssetDto> UpdateAsync(Guid id, UpdateAssetDto dto, Guid userId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Filter parameters for asset queries
/// </summary>
public record AssetFilterParams : PaginationParams
{
    public EnvironmentType? Environment { get; init; }
    public CriticalityLevel? Criticality { get; init; }
    public AssetType? AssetType { get; init; }
    public string? OwnerEmail { get; init; }
    public bool? IsActive { get; init; }
    public string? Search { get; init; }
}

/// <summary>
/// Scan profile management service interface
/// </summary>
public interface IScanProfileService
{
    Task<ScanProfileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScanProfileDto>> GetAllAsync(ScannerType? scannerType = null, CancellationToken cancellationToken = default);
    Task<ScanProfileDto> CreateAsync(CreateScanProfileDto dto, Guid userId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Scan execution service interface
/// </summary>
public interface IScanService
{
    Task<ScanRunDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<ScanRunDto>> GetAllAsync(ScanFilterParams filter, CancellationToken cancellationToken = default);
    Task<ScanRunDto> CreateAsync(CreateScanRunDto dto, Guid userId, CancellationToken cancellationToken = default);
    Task CancelAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Filter parameters for scan queries
/// </summary>
public record ScanFilterParams : PaginationParams
{
    public ScannerType? ScannerType { get; init; }
    public ScanStatus? Status { get; init; }
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
}

/// <summary>
/// Audit logging service interface
/// </summary>
public interface IAuditService
{
    Task LogAsync(string action, string entityType, Guid? entityId, object? oldValues, object? newValues, 
        Guid? userId, string? ipAddress, string? userAgent, string? requestId, CancellationToken cancellationToken = default);
}
