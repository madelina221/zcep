using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.DTOs;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class FindingsController : ControllerBase
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<FindingsController> _logger;

    public FindingsController(ZCepDbContext context, ILogger<FindingsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get all findings with filtering and pagination
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<FindingDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? assetId,
        [FromQuery] FindingSeverity? severity,
        [FromQuery] FindingStatus? status,
        [FromQuery] ScannerType? scannerType,
        [FromQuery] bool? isActive = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Findings
            .Include(f => f.Asset)
            .AsQueryable();

        // Apply filters
        if (assetId.HasValue)
            query = query.Where(f => f.AssetId == assetId.Value);

        if (severity.HasValue)
            query = query.Where(f => f.Severity == severity.Value);

        if (status.HasValue)
            query = query.Where(f => f.Status == status.Value);

        if (scannerType.HasValue)
            query = query.Where(f => f.ScannerType == scannerType.Value);

        if (isActive.HasValue)
            query = query.Where(f => f.IsActive == isActive.Value);

        // Count
        var totalItems = await query.CountAsync(cancellationToken);

        // Paginate
        var findings = await query
            .OrderByDescending(f => f.RiskScore)
            .ThenByDescending(f => f.FirstSeenAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new FindingDto
            {
                Id = f.Id,
                Title = f.Title,
                Description = f.Description,
                Severity = f.Severity,
                CvssScore = f.CvssScore,
                RiskScore = f.RiskScore,
                Status = f.Status,
                VulnerabilityId = f.VulnerabilityId,
                Endpoint = f.Endpoint,
                AssetId = f.AssetId,
                AssetHostname = f.Asset.Hostname,
                FirstSeenAt = f.FirstSeenAt,
                LastSeenAt = f.LastSeenAt,
                OccurrenceCount = f.OccurrenceCount
            })
            .ToListAsync(cancellationToken);

        var result = new PagedResult<FindingDto>
        {
            Items = findings,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };

        return Ok(new ApiResponse<PagedResult<FindingDto>>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Get finding by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<FindingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var finding = await _context.Findings
            .Include(f => f.Asset)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        if (finding == null)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Finding {id} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }

        var dto = new FindingDto
        {
            Id = finding.Id,
            Title = finding.Title,
            Description = finding.Description,
            Severity = finding.Severity,
            CvssScore = finding.CvssScore,
            RiskScore = finding.RiskScore,
            Status = finding.Status,
            VulnerabilityId = finding.VulnerabilityId,
            Endpoint = finding.Endpoint,
            AssetId = finding.AssetId,
            AssetHostname = finding.Asset.Hostname,
            FirstSeenAt = finding.FirstSeenAt,
            LastSeenAt = finding.LastSeenAt,
            OccurrenceCount = finding.OccurrenceCount
        };

        return Ok(new ApiResponse<FindingDto>
        {
            Data = dto,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Update finding status
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<FindingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id, 
        [FromBody] UpdateFindingStatusDto dto,
        CancellationToken cancellationToken)
    {
        var finding = await _context.Findings
            .Include(f => f.Asset)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        if (finding == null)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Finding {id} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }

        finding.Status = dto.Status;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Finding {FindingId} status updated to {Status}", id, dto.Status);

        var result = new FindingDto
        {
            Id = finding.Id,
            Title = finding.Title,
            Description = finding.Description,
            Severity = finding.Severity,
            CvssScore = finding.CvssScore,
            RiskScore = finding.RiskScore,
            Status = finding.Status,
            VulnerabilityId = finding.VulnerabilityId,
            Endpoint = finding.Endpoint,
            AssetId = finding.AssetId,
            AssetHostname = finding.Asset.Hostname,
            FirstSeenAt = finding.FirstSeenAt,
            LastSeenAt = finding.LastSeenAt,
            OccurrenceCount = finding.OccurrenceCount
        };

        return Ok(new ApiResponse<FindingDto>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }
}

public record UpdateFindingStatusDto
{
    public FindingStatus Status { get; init; }
    public string? Reason { get; init; }
}
