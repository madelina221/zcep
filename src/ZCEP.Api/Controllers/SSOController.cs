using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.Interfaces;
using ZCEP.Infrastructure.Services; // Ensure access to AuthService concrete class if interface unavailable or use IAuthService
// Note: Assuming IAuthService is available or we use AuthService if registered
// Ideally use interfaces.

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/auth/sso")]
public class SSOController : ControllerBase
{
    private readonly ISSOService _ssoService;
    private readonly IAuthService _authService;
    private readonly ILogger<SSOController> _logger;

    public SSOController(
        ISSOService ssoService,
        IAuthService authService,
        ILogger<SSOController> logger)
    {
        _ssoService = ssoService;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Discovery endpoint to determine if user should perform SSO
    /// </summary>
    [HttpPost("discovery")]
    [AllowAnonymous]
    public async Task<IActionResult> Discovery([FromBody] DiscoveryRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var authorizeUrl = await _ssoService.GetAuthorizeUrlAsync(request.Email, cancellationToken);
            
            if (!string.IsNullOrEmpty(authorizeUrl))
            {
                return Ok(new { flow = "sso", redirectUrl = authorizeUrl });
            }

            // Fallback to password
            return Ok(new { flow = "password" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SSO Discovery failed for {Email}", request.Email);
            return StatusCode(500, new { message = "Discovery failed" });
        }
    }

    /// <summary>
    /// Callback endpoint for OIDC code
    /// </summary>
    [HttpGet("callback")]
    [AllowAnonymous]
    public async Task<IActionResult> Callback([FromQuery] string code, [FromQuery] string state, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state))
            {
                return BadRequest("Invalid callback parameters");
            }

            // state contains TenantId in our implementation
            if (!Guid.TryParse(state, out var tenantId))
            {
                return BadRequest("Invalid state parameter");
            }

            var userInfo = await _ssoService.HandleCallbackAsync(code, tenantId, cancellationToken);
            
            // Login with retrieved user info
            var authResult = await _authService.LoginFromSSOAsync(userInfo, tenantId, cancellationToken);

            // Redirect to frontend with tokens
            // Frontend URL should be configurable
            // For dev: http://localhost:3000/sso-callback
            
            var frontendUrl = "http://localhost:3000"; // Should come from config
            var redirectUrl = $"{frontendUrl}/sso-callback?token={authResult.AccessToken}&refreshToken={authResult.RefreshToken}";
            
            return Redirect(redirectUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SSO Callback failed");
            // Redirect to frontend error page
            return Redirect("http://localhost:3000/login?error=sso_failed");
        }
    }
}

public class DiscoveryRequest
{
    public string Email { get; set; } = string.Empty;
}
