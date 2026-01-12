using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.DTOs;
using ZCEP.Application.Interfaces;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AssetsController : ControllerBase
{
    private readonly IAssetService _assetService;
    private readonly ILogger<AssetsController> _logger;

    public AssetsController(IAssetService assetService, ILogger<AssetsController> logger)
    {
        _assetService = assetService;
        _logger = logger;
    }

    /// <summary>
    /// Get all assets with filtering and pagination
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AssetDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] AssetFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await _assetService.GetAllAsync(filter, cancellationToken);
        
        return Ok(new ApiResponse<PagedResult<AssetDto>>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Get asset by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AssetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var asset = await _assetService.GetByIdAsync(id, cancellationToken);
        
        if (asset == null)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {id} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }

        return Ok(new ApiResponse<AssetDto>
        {
            Data = asset,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Create a new asset
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AssetDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateAssetDto dto, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId =  User.Identity?.IsAuthenticated == true && Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) 
            ? id 
            : Guid.Empty;

        try
        {
            var asset = await _assetService.CreateAsync(dto, userId, cancellationToken);
            
            _logger.LogInformation("Asset created: {AssetId} - {Hostname}", asset.Id, asset.Hostname);

            return CreatedAtAction(
                nameof(GetById), 
                new { id = asset.Id },
                new ApiResponse<AssetDto>
                {
                    Data = asset,
                    Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create asset: {Hostname}", dto.Hostname);
            
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "CREATE_FAILED", Message = ex.Message },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Update an existing asset
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AssetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAssetDto dto, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.NewGuid(); // Placeholder

        try
        {
            var asset = await _assetService.UpdateAsync(id, dto, userId, cancellationToken);
            
            _logger.LogInformation("Asset updated: {AssetId}", id);

            return Ok(new ApiResponse<AssetDto>
            {
                Data = asset,
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {id} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }

    /// <summary>
    /// Delete (deactivate) an asset
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        // TODO: Get user ID from JWT claims
        var userId = Guid.NewGuid(); // Placeholder

        try
        {
            await _assetService.DeleteAsync(id, userId, cancellationToken);
            
            _logger.LogInformation("Asset deleted: {AssetId}", id);

            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "NOT_FOUND", Message = $"Asset {id} not found" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }
    }
}
