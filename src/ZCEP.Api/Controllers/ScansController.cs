using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.DTOs;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ScansController : ControllerBase
{
    private readonly INmapService _nmapService;
    private readonly IOpenVasService _openVasService;
    private readonly IZapService _zapService;
    private readonly IScanService _scanService;
    private readonly IBulkScanService _bulkScanService;
    private readonly ILogger<ScansController> _logger;

    public ScansController(
        INmapService nmapService, 
        IOpenVasService openVasService,
        IZapService zapService,
        IScanService scanService,
        IBulkScanService bulkScanService,
        ILogger<ScansController> logger)
    {
        _nmapService = nmapService;
        _openVasService = openVasService;
        _zapService = zapService;
        _scanService = scanService;
        _bulkScanService = bulkScanService;
        _logger = logger;
    }

    /// <summary>
    /// Trigger a manual Nmap scan for an asset
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ScanRunDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ScanFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await _scanService.GetAllAsync(filter, cancellationToken);
        
        return Ok(new ApiResponse<PagedResult<ScanRunDto>>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ScanRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _scanService.GetByIdAsync(id, cancellationToken);
        if (result == null) 
        {
             return NotFound(new ApiResponse<object>
             {
                 Success = false,
                 Error = new ApiError { Code = "NOT_FOUND", Message = $"Scan {id} not found" },
                 Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
             });
        }
        
        return Ok(new ApiResponse<ScanRunDto>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    [HttpPost("nmap/{assetId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ScanRunDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TriggerNmapScan(Guid assetId, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.Empty; // Placeholder to avoid FK violation

        try
        {
            _logger.LogInformation("Triggering Nmap scan for asset: {AssetId}", assetId);

            var scanRun = await _nmapService.ExecuteScanAsync(assetId, userId, cancellationToken);

            var dto = new ScanRunDto
            {
                Id = scanRun.Id,
                ScanName = scanRun.ScanName,
                ScannerType = scanRun.ScannerType,
                TriggerType = scanRun.TriggerType,
                Status = scanRun.Status,
                StartedAt = scanRun.StartedAt,
                CompletedAt = scanRun.CompletedAt,
                TargetCount = scanRun.TargetCount,
                FindingCount = scanRun.FindingCount,
                NewFindingCount = scanRun.NewFindingCount,
                ErrorMessage = scanRun.ErrorMessage,
                CreatedAt = scanRun.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetById),
                new { id = scanRun.Id },
                new ApiResponse<ScanRunDto>
                {
                    Data = dto,
                    Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
                });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {assetId} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute Nmap scan for asset: {AssetId}", assetId);
            
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "SCAN_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }



    /// <summary>
    /// Trigger an OpenVAS vulnerability scan for an asset
    /// </summary>
    [HttpPost("openvas/{assetId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ScanRunDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TriggerOpenVasScan(Guid assetId, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.Empty; // Placeholder to avoid FK violation

        try
        {
            _logger.LogInformation("Triggering OpenVAS scan for asset: {AssetId}", assetId);

            var scanRun = await _openVasService.ExecuteScanAsync(assetId, userId, cancellationToken);

            var dto = new ScanRunDto
            {
                Id = scanRun.Id,
                ScanName = scanRun.ScanName,
                ScannerType = scanRun.ScannerType,
                TriggerType = scanRun.TriggerType,
                Status = scanRun.Status,
                StartedAt = scanRun.StartedAt,
                CompletedAt = scanRun.CompletedAt,
                TargetCount = scanRun.TargetCount,
                FindingCount = scanRun.FindingCount,
                NewFindingCount = scanRun.NewFindingCount,
                ErrorMessage = scanRun.ErrorMessage,
                CreatedAt = scanRun.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetById),
                new { id = scanRun.Id },
                new ApiResponse<ScanRunDto>
                {
                    Data = dto,
                    Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
                });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {assetId} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute OpenVAS scan for asset: {AssetId}", assetId);
            
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "SCAN_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Get OpenVAS service status
    /// </summary>
    [HttpGet("openvas/status")]
    [ProducesResponseType(typeof(ApiResponse<OpenVasStatus>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOpenVasStatus(CancellationToken cancellationToken)
    {
        var status = await _openVasService.GetStatusAsync(cancellationToken);
        
        return Ok(new ApiResponse<OpenVasStatus>
        {
            Data = status,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Trigger a ZAP web scan for an asset
    /// </summary>
    [HttpPost("zap/{assetId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ScanRunDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TriggerZapScan(Guid assetId, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.Empty; // Placeholder to avoid FK violation

        try
        {
            _logger.LogInformation("Triggering ZAP scan for asset: {AssetId}", assetId);

            var scanRun = await _zapService.ExecuteScanAsync(assetId, userId, cancellationToken);

            var dto = new ScanRunDto
            {
                Id = scanRun.Id,
                ScanName = scanRun.ScanName,
                ScannerType = scanRun.ScannerType,
                TriggerType = scanRun.TriggerType,
                Status = scanRun.Status,
                StartedAt = scanRun.StartedAt,
                CompletedAt = scanRun.CompletedAt,
                TargetCount = scanRun.TargetCount,
                FindingCount = scanRun.FindingCount,
                NewFindingCount = scanRun.NewFindingCount,
                ErrorMessage = scanRun.ErrorMessage,
                CreatedAt = scanRun.CreatedAt
            };

            return CreatedAtAction(
                nameof(GetById),
                new { id = scanRun.Id },
                new ApiResponse<ScanRunDto>
                {
                    Data = dto,
                    Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
                });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {assetId} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute ZAP scan for asset: {AssetId}", assetId);
            
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "SCAN_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Get ZAP service status
    /// </summary>
    [HttpGet("zap/status")]
    [ProducesResponseType(typeof(ApiResponse<ZapStatus>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetZapStatus(CancellationToken cancellationToken)
    {
        var status = await _zapService.GetStatusAsync(cancellationToken);
        
        return Ok(new ApiResponse<ZapStatus>
        {
            Data = status,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    // ==================== BULK SCAN ENDPOINTS ====================

    /// <summary>
    /// Queue multiple assets for scanning
    /// </summary>
    [HttpPost("bulk")]
    [ProducesResponseType(typeof(ApiResponse<BulkScanResult>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TriggerBulkScan(
        [FromBody] BulkScanRequest request, 
        CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.Empty;

        try
        {
            _logger.LogInformation(
                "Triggering bulk {ScannerType} scan for {Count} assets", 
                request.ScannerType, request.AssetIds.Count);

            var result = await _bulkScanService.EnqueueBulkScanAsync(
                request.AssetIds, 
                request.ScannerType, 
                userId, 
                cancellationToken);

            return Ok(new ApiResponse<BulkScanResult>
            {
                Data = result,
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to queue bulk scan");
            
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "BULK_SCAN_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Get scan queue status
    /// </summary>
    [HttpGet("queue/status")]
    [ProducesResponseType(typeof(ApiResponse<ScanQueueStatus>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQueueStatus(CancellationToken cancellationToken)
    {
        var status = await _bulkScanService.GetQueueStatusAsync(cancellationToken);
        
        return Ok(new ApiResponse<ScanQueueStatus>
        {
            Data = status,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Cancel a queued or running scan
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelScan(Guid id, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.Empty;

        var result = await _bulkScanService.CancelScanAsync(id, userId, cancellationToken);
        
        if (!result)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = "Scan not found or cannot be cancelled" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }

        return Ok(new ApiResponse<bool>
        {
            Data = true,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }
}

/// <summary>
/// Request model for bulk scanning
/// </summary>
public record BulkScanRequest
{
    public List<Guid> AssetIds { get; init; } = new();
    public ScannerType ScannerType { get; init; }
}
