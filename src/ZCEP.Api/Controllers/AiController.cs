using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Infrastructure.Data;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

/// <summary>
/// AI-powered security analysis endpoints
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AiController : ControllerBase
{
    private readonly IAiService _aiService;
    private readonly ZCepDbContext _context;
    private readonly ILogger<AiController> _logger;

    public AiController(
        IAiService aiService,
        ZCepDbContext context,
        ILogger<AiController> logger)
    {
        _aiService = aiService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get AI service status
    /// </summary>
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(CancellationToken cancellationToken)
    {
        var status = await _aiService.GetStatusAsync(cancellationToken);
        return Ok(status);
    }

    /// <summary>
    /// Analyze a specific finding with AI
    /// </summary>
    [HttpPost("analyze/finding/{id:guid}")]
    public async Task<IActionResult> AnalyzeFinding(Guid id, CancellationToken cancellationToken)
    {
        var finding = await _context.Findings
            .Include(f => f.Asset)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        if (finding == null)
            return NotFound(new { error = "Finding not found" });

        var result = await _aiService.AnalyzeFindingAsync(finding, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Analyze all findings from a scan run
    /// </summary>
    [HttpPost("analyze/scan/{scanRunId:guid}")]
    public async Task<IActionResult> AnalyzeScanFindings(Guid scanRunId, CancellationToken cancellationToken)
    {
        var findings = await _context.Findings
            .Where(f => f.ScanRunId == scanRunId)
            .Include(f => f.Asset)
            .ToListAsync(cancellationToken);

        if (!findings.Any())
            return NotFound(new { error = "No findings found for this scan" });

        var result = await _aiService.AnalyzeFindingsAsync(findings, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Generate remediation plan for a finding
    /// </summary>
    [HttpPost("remediation/{findingId:guid}")]
    public async Task<IActionResult> GenerateRemediationPlan(Guid findingId, CancellationToken cancellationToken)
    {
        var finding = await _context.Findings
            .Include(f => f.Asset)
            .FirstOrDefaultAsync(f => f.Id == findingId, cancellationToken);

        if (finding == null)
            return NotFound(new { error = "Finding not found" });

        var plan = await _aiService.GenerateRemediationPlanAsync(finding, cancellationToken);
        return Ok(new { findingId, remediationPlan = plan });
    }

    /// <summary>
    /// Generate executive summary for a scan run
    /// </summary>
    [HttpPost("summary/scan/{scanRunId:guid}")]
    public async Task<IActionResult> GenerateExecutiveSummary(Guid scanRunId, CancellationToken cancellationToken)
    {
        var findings = await _context.Findings
            .Where(f => f.ScanRunId == scanRunId)
            .ToListAsync(cancellationToken);

        if (!findings.Any())
            return NotFound(new { error = "No findings found for this scan" });

        var summary = await _aiService.GenerateExecutiveSummaryAsync(findings, cancellationToken);
        return Ok(new { scanRunId, executiveSummary = summary });
    }

    /// <summary>
    /// Generate executive summary for an asset
    /// </summary>
    [HttpPost("summary/asset/{assetId:guid}")]
    public async Task<IActionResult> GenerateAssetSummary(Guid assetId, CancellationToken cancellationToken)
    {
        var findings = await _context.Findings
            .Where(f => f.AssetId == assetId && f.IsActive)
            .ToListAsync(cancellationToken);

        if (!findings.Any())
            return NotFound(new { error = "No findings found for this asset" });

        var summary = await _aiService.GenerateExecutiveSummaryAsync(findings, cancellationToken);
        return Ok(new { assetId, executiveSummary = summary });
    }

    /// <summary>
    /// Batch analyze multiple findings
    /// </summary>
    [HttpPost("analyze/batch")]
    public async Task<IActionResult> BatchAnalyze([FromBody] BatchAnalyzeRequest request, CancellationToken cancellationToken)
    {
        var findings = await _context.Findings
            .Where(f => request.FindingIds.Contains(f.Id))
            .Include(f => f.Asset)
            .ToListAsync(cancellationToken);

        if (!findings.Any())
            return NotFound(new { error = "No findings found" });

        var results = new List<object>();
        foreach (var finding in findings)
        {
            var result = await _aiService.AnalyzeFindingAsync(finding, cancellationToken);
            results.Add(new { findingId = finding.Id, analysis = result });
        }

        return Ok(new { count = results.Count, results });
    }
}

public record BatchAnalyzeRequest
{
    public List<Guid> FindingIds { get; init; } = new();
}
