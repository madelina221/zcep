using ZCEP.Domain.Enums;

namespace ZCEP.Application.DTOs;

// ==================== Asset DTOs ====================

public record AssetDto
{
    public Guid Id { get; init; }
    public string Hostname { get; init; } = string.Empty;
    public string? IpAddress { get; init; }
    public AssetType AssetType { get; init; }
    public EnvironmentType Environment { get; init; }
    public string OwnerUnit { get; init; } = string.Empty;
    public string? OwnerTeam { get; init; }
    public string OwnerEmail { get; init; } = string.Empty;
    public CriticalityLevel Criticality { get; init; }
    public bool InternetExposed { get; init; }
    public bool AuthRequired { get; init; }
    public Guid? ScanProfileId { get; init; }
    public string? ScanProfileName { get; init; }
    public DateTime? LastScanDate { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public FindingSummaryDto? FindingSummary { get; init; }
}

public record FindingSummaryDto
{
    public int Critical { get; init; }
    public int High { get; init; }
    public int Medium { get; init; }
    public int Low { get; init; }
}

public record CreateAssetDto
{
    public string? Hostname { get; init; }
    public string? IpAddress { get; init; }
    public AssetType AssetType { get; init; }
    public EnvironmentType Environment { get; init; }
    public string? OwnerUnit { get; init; }
    public string? OwnerTeam { get; init; }
    public string? OwnerEmail { get; init; }
    public CriticalityLevel Criticality { get; init; }
    public bool InternetExposed { get; init; }
    public bool AuthRequired { get; init; }
    public Dictionary<string, string>? TechnologyStack { get; init; }
    public Guid? ScanProfileId { get; init; }
    public string? CmdbSyncId { get; init; }
}

public record UpdateAssetDto
{
    public string? Hostname { get; init; }
    public string? IpAddress { get; init; }
    public AssetType? AssetType { get; init; }
    public EnvironmentType? Environment { get; init; }
    public string? OwnerUnit { get; init; }
    public string? OwnerTeam { get; init; }
    public string? OwnerEmail { get; init; }
    public CriticalityLevel? Criticality { get; init; }
    public bool? InternetExposed { get; init; }
    public bool? AuthRequired { get; init; }
    public Dictionary<string, string>? TechnologyStack { get; init; }
    public Guid? ScanProfileId { get; init; }
}

// ==================== ScanProfile DTOs ====================

public record ScanProfileDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public ScannerType ScannerType { get; init; }
    public int? RateLimit { get; init; }
    public int? MaxDurationMinutes { get; init; }
    public bool RequiresAuth { get; init; }
    public bool IsActive { get; init; }
    public int AssetCount { get; init; }
}

public record CreateScanProfileDto
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public ScannerType ScannerType { get; init; }
    public Dictionary<string, object> ScanPolicy { get; init; } = new();
    public int? RateLimit { get; init; }
    public int? MaxDurationMinutes { get; init; }
    public bool RequiresAuth { get; init; }
}

// ==================== ScanRun DTOs ====================

public record ScanRunDto
{
    public Guid Id { get; init; }
    public string ScanName { get; init; } = string.Empty;
    public ScannerType ScannerType { get; init; }
    public ScanTriggerType TriggerType { get; init; }
    public ScanStatus Status { get; init; }
    public DateTime? StartedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public int TargetCount { get; init; }
    public int FindingCount { get; init; }
    public int NewFindingCount { get; init; }
    public string? ErrorMessage { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record CreateScanRunDto
{
    public string ScanName { get; init; } = string.Empty;
    public ScannerType ScannerType { get; init; }
    public Guid? ScanProfileId { get; init; }
    public List<Guid> AssetIds { get; init; } = new();
}

// ==================== Finding DTOs ====================

public record FindingDto
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public FindingSeverity Severity { get; init; }
    public decimal? CvssScore { get; init; }
    public decimal? RiskScore { get; init; }
    public FindingStatus Status { get; init; }
    public string? VulnerabilityId { get; init; }
    public string? Endpoint { get; init; }
    public Guid AssetId { get; init; }
    public string AssetHostname { get; init; } = string.Empty;
    public DateTime FirstSeenAt { get; init; }
    public DateTime LastSeenAt { get; init; }
    public int OccurrenceCount { get; init; }
}

// ==================== Pagination ====================

public record PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}

public record PaginationParams
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

// ==================== API Response ====================

public record ApiResponse<T>
{
    public bool Success { get; init; } = true;
    public T? Data { get; init; }
    public ApiError? Error { get; init; }
    public ApiMeta Meta { get; init; } = new();
}

public record ApiError
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<FieldError>? Details { get; init; }
}

public record FieldError
{
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}

public record ApiMeta
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string? RequestId { get; init; }
}
