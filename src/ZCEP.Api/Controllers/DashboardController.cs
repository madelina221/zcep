using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.DTOs;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly ZCepDbContext _context;

    public DashboardController(ZCepDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get dashboard overview statistics
    /// </summary>
    [HttpGet("overview")]
    [ProducesResponseType(typeof(ApiResponse<DashboardOverviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken)
    {
        // Active findings by severity
        var findings = await _context.Findings
            .Where(f => f.IsActive && f.Status != FindingStatus.Fixed && f.Status != FindingStatus.Verified)
            .GroupBy(f => f.Severity)
            .Select(g => new { Severity = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // Asset counts
        var totalAssets = await _context.Assets.CountAsync(a => a.IsActive, cancellationToken);
        var scannedAssets = await _context.Assets.CountAsync(a => a.IsActive && a.LastScanDate != null, cancellationToken);

        // Recent scans
        var recentScans = await _context.ScanRuns
            .OrderByDescending(s => s.CreatedAt)
            .Take(5)
            .Select(s => new RecentScanDto
            {
                Id = s.Id,
                ScanName = s.ScanName,
                ScannerType = s.ScannerType,
                Status = s.Status,
                TargetCount = s.TargetCount,
                FindingCount = s.FindingCount,
                CompletedAt = s.CompletedAt
            })
            .ToListAsync(cancellationToken);

        // Top risky assets
        var topRiskyAssets = await _context.Assets
            .Where(a => a.IsActive)
            .Select(a => new
            {
                a.Id,
                a.Hostname,
                a.Environment,
                a.Criticality,
                RiskScore = a.Findings
                    .Where(f => f.IsActive && f.Status != FindingStatus.Fixed)
                    .Sum(f => (double?)f.RiskScore) ?? 0,
                OpenFindings = a.Findings
                    .Count(f => f.IsActive && f.Status != FindingStatus.Fixed)
            })
            .OrderByDescending(a => a.RiskScore)
            .Take(10)
            .ToListAsync(cancellationToken);

        var overview = new DashboardOverviewDto
        {
            FindingsBySeverity = new FindingSeverityCountDto
            {
                Critical = findings.FirstOrDefault(f => f.Severity == FindingSeverity.Critical)?.Count ?? 0,
                High = findings.FirstOrDefault(f => f.Severity == FindingSeverity.High)?.Count ?? 0,
                Medium = findings.FirstOrDefault(f => f.Severity == FindingSeverity.Medium)?.Count ?? 0,
                Low = findings.FirstOrDefault(f => f.Severity == FindingSeverity.Low)?.Count ?? 0,
                Info = findings.FirstOrDefault(f => f.Severity == FindingSeverity.Info)?.Count ?? 0
            },
            TotalAssets = totalAssets,
            ScannedAssets = scannedAssets,
            RecentScans = recentScans,
            TopRiskyAssets = topRiskyAssets.Select(a => new TopRiskyAssetDto
            {
                Id = a.Id,
                Hostname = a.Hostname,
                Environment = a.Environment,
                Criticality = a.Criticality,
                RiskScore = (decimal)a.RiskScore,
                OpenFindings = a.OpenFindings
            }).ToList()
        };

        return Ok(new ApiResponse<DashboardOverviewDto>
        {
            Data = overview,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Get finding trends over time
    /// </summary>
    [HttpGet("trends")]
    [ProducesResponseType(typeof(ApiResponse<List<TrendDataPointDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTrends([FromQuery] int days = 30, CancellationToken cancellationToken = default)
    {
        var startDate = DateTime.UtcNow.AddDays(-days).Date;

        var trends = await _context.Findings
            .Where(f => f.FirstSeenAt >= startDate)
            .GroupBy(f => f.FirstSeenAt.Date)
            .Select(g => new TrendDataPointDto
            {
                Date = g.Key,
                NewFindings = g.Count(),
                Critical = g.Count(f => f.Severity == FindingSeverity.Critical),
                High = g.Count(f => f.Severity == FindingSeverity.High)
            })
            .OrderBy(t => t.Date)
            .ToListAsync(cancellationToken);

        return Ok(new ApiResponse<List<TrendDataPointDto>>
        {
            Data = trends,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }
}

// Dashboard DTOs
public record DashboardOverviewDto
{
    public FindingSeverityCountDto FindingsBySeverity { get; init; } = new();
    public int TotalAssets { get; init; }
    public int ScannedAssets { get; init; }
    public IReadOnlyList<RecentScanDto> RecentScans { get; init; } = Array.Empty<RecentScanDto>();
    public IReadOnlyList<TopRiskyAssetDto> TopRiskyAssets { get; init; } = Array.Empty<TopRiskyAssetDto>();
}

public record FindingSeverityCountDto
{
    public int Critical { get; init; }
    public int High { get; init; }
    public int Medium { get; init; }
    public int Low { get; init; }
    public int Info { get; init; }
    public int Total => Critical + High + Medium + Low + Info;
}

public record RecentScanDto
{
    public Guid Id { get; init; }
    public string ScanName { get; init; } = string.Empty;
    public ScannerType ScannerType { get; init; }
    public ScanStatus Status { get; init; }
    public int TargetCount { get; init; }
    public int FindingCount { get; init; }
    public DateTime? CompletedAt { get; init; }
}

public record TopRiskyAssetDto
{
    public Guid Id { get; init; }
    public string Hostname { get; init; } = string.Empty;
    public EnvironmentType Environment { get; init; }
    public CriticalityLevel Criticality { get; init; }
    public decimal RiskScore { get; init; }
    public int OpenFindings { get; init; }
}

public record TrendDataPointDto
{
    public DateTime Date { get; init; }
    public int NewFindings { get; init; }
    public int Critical { get; init; }
    public int High { get; init; }
}
