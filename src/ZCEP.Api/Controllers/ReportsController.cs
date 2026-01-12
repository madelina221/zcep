using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.DTOs;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(IReportService reportService, ILogger<ReportsController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    /// <summary>
    /// Generate PDF report for a scan run
    /// </summary>
    [HttpGet("scan/{scanRunId:guid}")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetScanReport(Guid scanRunId, CancellationToken cancellationToken)
    {
        try
        {
            var pdfBytes = await _reportService.GenerateScanReportAsync(scanRunId, cancellationToken);
            
            return File(pdfBytes, "application/pdf", $"scan-report-{scanRunId:N}.pdf");
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Scan run {scanRunId} not found" }
            });
        }
    }

    /// <summary>
    /// Generate PDF report for an asset
    /// </summary>
    [HttpGet("asset/{assetId:guid}")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAssetReport(Guid assetId, CancellationToken cancellationToken)
    {
        try
        {
            var pdfBytes = await _reportService.GenerateAssetReportAsync(assetId, cancellationToken);
            
            return File(pdfBytes, "application/pdf", $"asset-report-{assetId:N}.pdf");
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {assetId} not found" }
            });
        }
    }

    /// <summary>
    /// Generate executive summary PDF report
    /// </summary>
    [HttpGet("executive-summary")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExecutiveSummary(
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GenerateExecutiveSummaryAsync(fromDate, toDate, cancellationToken);
        
        var from = fromDate ?? DateTime.UtcNow.AddDays(-30);
        var to = toDate ?? DateTime.UtcNow;
        
        return File(pdfBytes, "application/pdf", $"executive-summary-{from:yyyyMMdd}-{to:yyyyMMdd}.pdf");
    }
}
