using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.DTOs;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService, 
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Login with username and password
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);

        if (!result.Success)
        {
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "AUTH_FAILED", Message = result.Error ?? "Authentication failed" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }

        return Ok(new ApiResponse<AuthResult>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Refresh access token
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var result = await _authService.RefreshTokenAsync(request.RefreshToken, cancellationToken);

        if (!result.Success)
        {
            return Unauthorized(new ApiResponse<object>
            {
                Success = false,
                Error = new ApiError { Code = "REFRESH_FAILED", Message = result.Error ?? "Token refresh failed" },
                Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
            });
        }

        return Ok(new ApiResponse<AuthResult>
        {
            Data = result,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Get current user info
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult GetCurrentUser()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var username = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        var user = new UserDto
        {
            Id = Guid.TryParse(userId, out var id) ? id : Guid.Empty,
            Username = username ?? "",
            Email = email ?? "",
            Role = Enum.TryParse<Domain.Enums.UserRole>(role, out var r) ? r : Domain.Enums.UserRole.Viewer
        };

        return Ok(new ApiResponse<UserDto>
        {
            Data = user,
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Logout (revoke refresh token)
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        
        if (Guid.TryParse(userId, out var id))
        {
            var logoutUrl = await _authService.RevokeTokenAsync(id, cancellationToken);
            if (!string.IsNullOrEmpty(logoutUrl))
            {
                return Ok(new { message = "Logged out", redirectUrl = logoutUrl });
            }
        }

        return NoContent();
    }
}

