using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Application.Auth;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// JWT authentication configuration
/// </summary>
public class JwtConfig
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Z-CEP";
    public string Audience { get; set; } = "Z-CEP-API";
    public int AccessTokenExpirationMinutes { get; set; } = 60;
    public int RefreshTokenExpirationDays { get; set; } = 7;
}

/// <summary>
/// Authentication result
/// </summary>
public record AuthResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? AccessToken { get; init; }
    public string? RefreshToken { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public UserDto? User { get; init; }
}

public record UserDto
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public UserRole Role { get; init; }
}

public record LoginRequest
{
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}

public record RefreshTokenRequest
{
    public string RefreshToken { get; init; } = string.Empty;
}

/// <summary>
/// Interface for authentication service
/// </summary>
public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResult> LoginFromSSOAsync(SSOUserInfo userInfo, Guid tenantId, CancellationToken cancellationToken = default);
    Task<AuthResult> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task<string?> RevokeTokenAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetUserFromTokenAsync(string token, CancellationToken cancellationToken = default);
    ClaimsPrincipal? ValidateToken(string token);
}

/// <summary>
/// JWT authentication service implementation
/// </summary>
public class AuthService : IAuthService
{
    private readonly ZCepDbContext _context;
    private readonly JwtConfig _config;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        ZCepDbContext context,
        IOptions<JwtConfig> config,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        _context = context;
        _config = config.Value;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            // Find user (bypass tenant filter for login)
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => 
                    (u.Username == request.Username || u.Email == request.Username) && 
                    u.IsActive, 
                    cancellationToken);

            if (user == null)
            {
                _logger.LogWarning("Login failed: user not found - {Username}", request.Username);
                return new AuthResult
                {
                    Success = false,
                    Error = "Invalid credentials"
                };
            }

            // Verify password (in production, use proper password hashing)
            if (!VerifyPassword(request.Password, user.PasswordHash))
            {
                _logger.LogWarning("Login failed: invalid password - {Username}", request.Username);
                return new AuthResult
                {
                    Success = false,
                    Error = "Invalid credentials"
                };
            }

            // Generate tokens
            var accessToken = GenerateAccessToken(user);
            var refreshToken = GenerateRefreshToken();
            var expiresAt = DateTime.UtcNow.AddMinutes(_config.AccessTokenExpirationMinutes);

            // Store refresh token
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(_config.RefreshTokenExpirationDays);
            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User logged in: {Username}", request.Username);

            return new AuthResult
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresAt = expiresAt,
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = user.Role
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login error for user: {Username}", request.Username);
            return new AuthResult
            {
                Success = false,
                Error = "Authentication failed"
            };
        }
    }

    public async Task<AuthResult> LoginFromSSOAsync(SSOUserInfo userInfo, Guid tenantId, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrEmpty(userInfo.Username))
            {
                return new AuthResult { Success = false, Error = "Username is required" };
            }

            // Find or create user (bypass tenant filter for SSO login)
            // Check by Username OR Email to avoid unique constraint violations
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Username == userInfo.Username || (userInfo.Email != null && u.Email == userInfo.Email), cancellationToken);

            if (user == null)
            {
                // Create new user from SSO
                user = new User
                {
                    Id = Guid.NewGuid(),
                    Username = userInfo.Username,
                    Email = userInfo.Email ?? $"{userInfo.Username}@domain.local",
                    DisplayName = userInfo.Name,
                    Role = UserRole.Viewer, // Default role for SSO users
                    SsoId = userInfo.Username,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    SsoIdToken = userInfo.IdToken,
                    TenantId = tenantId != Guid.Empty ? tenantId : (await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(cancellationToken))?.Id ?? Guid.Empty
                };

                _context.Users.Add(user);
                _logger.LogInformation("Created new user from SSO: {Username}", userInfo.Username);
            }
            else
            {
                // Update existing user info from SSO
                if (!string.IsNullOrEmpty(userInfo.Email))
                    user.Email = userInfo.Email;
                if (!string.IsNullOrEmpty(userInfo.Name))
                    user.DisplayName = userInfo.Name;
                
                // Update SSO Id Token for Logout
                if (!string.IsNullOrEmpty(userInfo.IdToken))
                    user.SsoIdToken = userInfo.IdToken;

                user.UpdatedAt = DateTime.UtcNow;

                _logger.LogInformation("Updated existing user from SSO: {Username}", userInfo.Username);
            }

            // Generate tokens
            var accessToken = GenerateAccessToken(user);
            var refreshToken = GenerateRefreshToken();
            var expiresAt = DateTime.UtcNow.AddMinutes(_config.AccessTokenExpirationMinutes);

            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(_config.RefreshTokenExpirationDays);
            user.LastLoginAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("SSO login successful: {Username}", userInfo.Username);

            return new AuthResult
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresAt = expiresAt,
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = user.Role
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SSO login error for user: {Username}", userInfo.Username);
            return new AuthResult
            {
                Success = false,
                Error = "SSO authentication failed"
            };
        }
    }

    public async Task<AuthResult> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => 
                    u.RefreshToken == refreshToken && 
                    u.RefreshTokenExpiresAt > DateTime.UtcNow &&
                    u.IsActive, 
                    cancellationToken);

            if (user == null)
            {
                return new AuthResult
                {
                    Success = false,
                    Error = "Invalid or expired refresh token"
                };
            }

            // Generate new tokens
            var newAccessToken = GenerateAccessToken(user);
            var newRefreshToken = GenerateRefreshToken();
            var expiresAt = DateTime.UtcNow.AddMinutes(_config.AccessTokenExpirationMinutes);

            // Update refresh token
            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(_config.RefreshTokenExpirationDays);
            await _context.SaveChangesAsync(cancellationToken);

            return new AuthResult
            {
                Success = true,
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken,
                ExpiresAt = expiresAt,
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    Role = user.Role
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token refresh error");
            return new AuthResult
            {
                Success = false,
                Error = "Token refresh failed"
            };
        }
    }

    public async Task<string?> RevokeTokenAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);
        if (user == null) return null;

        user.RefreshToken = null;
        user.RefreshTokenExpiresAt = null;
        
        // Check for SSO Logout Endpoint
        string? logoutUrl = null;
        if (user.TenantId != Guid.Empty)
        {
            var ssoConfig = await _context.TenantSSOConfigs
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.TenantId == user.TenantId && c.IsActive, cancellationToken);
            
            _logger.LogInformation("SSO Logout Check: User Tenant {TenantId}, Config Found: {HasConfig}, LogoutEndpoint: {LogoutEndpoint}", 
                user.TenantId, ssoConfig != null, ssoConfig?.LogoutEndpoint);

            if (ssoConfig != null && !string.IsNullOrEmpty(ssoConfig.LogoutEndpoint))
            {
                var logoutUri = ssoConfig.LogoutEndpoint;
                
                // Append standard OIDC logout parameters if we are in OIDC mode (default)
                // For Zorlu SSO: id_token_hint required, post_logout_redirect_uri required
                if (!string.IsNullOrEmpty(user.SsoIdToken))
                {
                    var frontendUrl = _configuration["App:FrontendUrl"] ?? "https://zcep.zorlu.com";
                    var postLogoutUri = $"{frontendUrl}/login"; 
                    // Use a separator based on existing query params
                    var separator = logoutUri.Contains("?") ? "&" : "?";
                    logoutUri += $"{separator}id_token_hint={user.SsoIdToken}&post_logout_redirect_uri={Uri.EscapeDataString(postLogoutUri)}";
                    
                    _logger.LogInformation("SSO Logout URL Constructed: {Url}", logoutUri);
                }
                else
                {
                     _logger.LogWarning("SSO Logout: User {UserId} has no SsoIdToken", userId);
                }
                
                logoutUrl = logoutUri;
            }
        }
        else
        {
            _logger.LogWarning("SSO Logout: User {UserId} has no TenantId", userId);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Token revoked for user: {UserId}. Returning LogoutUrl: {LogoutUrl}", userId, logoutUrl);
        return logoutUrl;
    }

    public async Task<User?> GetUserFromTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var principal = ValidateToken(token);
        if (principal == null) return null;

        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId)) return null;

        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken);
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_config.Secret);

            var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _config.Issuer,
                ValidateAudience = true,
                ValidAudience = _config.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out _);

            return principal;
        }
        catch
        {
            return null;
        }
    }

    private string GenerateAccessToken(User user)
    {
        var key = Encoding.UTF8.GetBytes(_config.Secret);
        var securityKey = new SymmetricSecurityKey(key);
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("sub", user.Id.ToString()),
            new Claim("jti", Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config.Issuer,
            audience: _config.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_config.AccessTokenExpirationMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    private static bool VerifyPassword(string password, string? passwordHash)
    {
        if (string.IsNullOrEmpty(passwordHash)) return false;
        
        // In production, use BCrypt or similar
        // For now, simple comparison (hash = SHA256)
        using var sha = SHA256.Create();
        var hash = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(password)));
        return hash == passwordHash;
    }
}
