using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.DTOs;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
public class SchedulerController : ControllerBase
{
    private readonly IScanSchedulerService _schedulerService;
    private readonly ILogger<SchedulerController> _logger;

    public SchedulerController(IScanSchedulerService schedulerService, ILogger<SchedulerController> logger)
    {
        _schedulerService = schedulerService;
        _logger = logger;
    }

    /// <summary>
    /// Schedule an immediate scan for an asset
    /// </summary>
    [HttpPost("scan/{assetId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ScheduleJobResult>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ScheduleImmediateScan(
        Guid assetId,
        [FromQuery] ScannerType scannerType = ScannerType.Nmap,
        CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        try
        {
            var jobId = await _schedulerService.ScheduleAssetScanAsync(assetId, scannerType, userId, cancellationToken);

            return Accepted(new ApiResponse<ScheduleJobResult>
            {
                Data = new ScheduleJobResult
                {
                    JobId = jobId,
                    Status = "queued",
                    Message = $"{scannerType} scan scheduled for asset {assetId}"
                },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to schedule scan for asset: {AssetId}", assetId);
            
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "SCHEDULE_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Schedule scan for all assets in a profile
    /// </summary>
    [HttpPost("profile/{profileId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ScheduleJobResult>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ScheduleProfileScan(Guid profileId, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        try
        {
            var jobId = await _schedulerService.ScheduleProfileScanAsync(profileId, userId, cancellationToken);

            return Accepted(new ApiResponse<ScheduleJobResult>
            {
                Data = new ScheduleJobResult
                {
                    JobId = jobId,
                    Status = "queued",
                    Message = $"Profile scan scheduled for profile {profileId}"
                },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Profile {profileId} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Create a recurring scan schedule
    /// </summary>
    [HttpPost("recurring")]
    [Authorize(Policy = "OperatorOrAdmin")]
    [ProducesResponseType(typeof(ApiResponse<ScheduleJobResult>), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRecurringScan(
        [FromBody] CreateRecurringScanRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        try
        {
            var scheduledRequest = new ScheduledScanRequest
            {
                AssetId = request.AssetId,
                ScannerType = request.ScannerType,
                UserId = userId,
                CronExpression = request.CronExpression,
                JobName = request.JobName
            };

            var jobId = await _schedulerService.ScheduleRecurringScanAsync(scheduledRequest, cancellationToken);

            return StatusCode(201, new ApiResponse<ScheduleJobResult>
            {
                Data = new ScheduleJobResult
                {
                    JobId = jobId,
                    Status = "scheduled",
                    Message = $"Recurring scan created with cron: {request.CronExpression}"
                },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create recurring scan");
            
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "SCHEDULE_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Delete a recurring scan
    /// </summary>
    [HttpDelete("recurring/{jobId}")]
    [Authorize(Policy = "OperatorOrAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteRecurringScan(string jobId, CancellationToken cancellationToken)
    {
        await _schedulerService.RemoveRecurringScanAsync(jobId, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Get all scheduled jobs
    /// </summary>
    [HttpGet("jobs")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ScheduledJobInfo>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetScheduledJobs(CancellationToken cancellationToken)
    {
        var jobs = await _schedulerService.GetScheduledJobsAsync(cancellationToken);

        return Ok(new ApiResponse<IReadOnlyList<ScheduledJobInfo>>
        {
            Data = jobs,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    private Guid GetCurrentUserId()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userId, out var id) ? id : Guid.Empty;
    }
}

public record CreateRecurringScanRequest
{
    public Guid AssetId { get; init; }
    public ScannerType ScannerType { get; init; }
    public string CronExpression { get; init; } = ScanCronExpressions.Daily2AM;
    public string? JobName { get; init; }
}

public record ScheduleJobResult
{
    public string JobId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Message { get; init; }
}
