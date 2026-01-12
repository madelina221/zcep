using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ZCEP.Application.Auth;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public class SSOService : ISSOService
{
    private readonly ZCepDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SSOService> _logger;

    public SSOService(
        ZCepDbContext context,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<SSOService> logger)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string?> GetAuthorizeUrlAsync(string email, CancellationToken cancellationToken = default)
    {
        var redirectUri = $"{_configuration["App:ApiBaseUrl"]}/api/auth/sso/callback";
        
        // 1. Find user to look up TenantId
        var user = await _context.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        Guid tenantId = Guid.Empty;
        TenantSSOConfig? ssoConfig = null;

        if (user == null)
        {
            // Check if ANY tenant claims this domain for JIT (Global SSO)
            var domain = email.Split('@').LastOrDefault();
            if (!string.IsNullOrEmpty(domain))
            {
                // Fetch all active configs that might contain the domain (optimization: simple Contains at DB level)
                // We bring them to memory to split and check exact match to avoid false positives (e.g. "estel.com" matching "vestel.com")
                var potentialConfigs = await _context.TenantSSOConfigs
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(c => c.IsActive && c.AllowedEmailDomains != null && c.AllowedEmailDomains.Contains(domain))
                    .ToListAsync(cancellationToken);

                // Find the first one that explicitly lists the domain
                ssoConfig = potentialConfigs.FirstOrDefault(c => 
                    c.AllowedEmailDomains!
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(d => d.Trim())
                        .Contains(domain, StringComparer.OrdinalIgnoreCase));

                if (ssoConfig != null)
                {
                    tenantId = ssoConfig.TenantId;
                }
            }
            
            if (ssoConfig == null)
            {
                _logger.LogWarning("SSO Discovery: User not found for email {Email} and no default tenant SSO available.", email);
                return null;
            }
        }
        else if (user.TenantId == default)
        {
             _logger.LogWarning("SSO Discovery: User {Email} has no TenantId", email);
             return null;
        }
        else // User found and has tenant
        {
            tenantId = user.TenantId;
            ssoConfig = await _context.TenantSSOConfigs
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.TenantId == user.TenantId && c.IsActive, cancellationToken);
        }

        if (ssoConfig == null)
        {
            _logger.LogWarning("SSO Discovery: No active SSO config found for Tenant {TenantId} (User: {Email})", tenantId, email);
            return null;
        }

        if (tenantId == Guid.Empty)
        {
             _logger.LogWarning("SSO Discovery: No tenant found to attach session to.");
             return null;
        }

        var state = tenantId.ToString();
        var authority = ssoConfig.Authority;
        // Construct combined ClientId:ClientSecret for the Authorize URL as well, to match legacy behavior
        // WARNING: This exposes the client secret in the URL, but is required for this specific provider configuration.
        var clientId = $"{ssoConfig.ClientId}:{ssoConfig.ClientSecret}";
        var scope = !string.IsNullOrEmpty(ssoConfig.Scope) ? ssoConfig.Scope : "openid profile email";
        var authEndpoint = !string.IsNullOrEmpty(ssoConfig.AuthorizationEndpoint)
            ? ssoConfig.AuthorizationEndpoint
            : $"{ssoConfig.Authority.TrimEnd('/')}/oauth2/v2.0/authorize";

        var queryParams = new Dictionary<string, string>
        {
            { "client_id", clientId },
            { "response_type", "code" },
            { "redirect_uri", redirectUri },
            { "scope", scope },
            { "state", state }
        };

        var queryString = string.Join("&", queryParams.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        return $"{authEndpoint}?{queryString}";
    }

    public async Task<SSOUserInfo> HandleCallbackAsync(string code, Guid tenantId, CancellationToken cancellationToken = default)
    {
        var ssoConfig = await _context.TenantSSOConfigs
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.IsActive, cancellationToken);

        if (ssoConfig == null)
            throw new Exception("SSO Configuration not found or inactive");

        var redirectUri = $"{_configuration["App:ApiBaseUrl"]}/api/auth/sso/callback";
        var client = _httpClientFactory.CreateClient();
        
        var tokenEndpoint = !string.IsNullOrEmpty(ssoConfig.TokenEndpoint)
            ? ssoConfig.TokenEndpoint
            : $"{ssoConfig.Authority.TrimEnd('/')}/oauth2/v2.0/token";

        // User requested ClientId:ClientSecret combined as the client_id parameter
        // This mirrors the previous appsettings.json configuration where "ClientId" key contained "ID:Secret"
        var combinedClientId = $"{ssoConfig.ClientId}:{ssoConfig.ClientSecret}";

        var requestBody = new Dictionary<string, string>
        {
            { "client_id", combinedClientId },
            { "code", code },
            { "redirect_uri", redirectUri },
            { "grant_type", "authorization_code" },
            { "client_secret", ssoConfig.ClientSecret }
        };

        var response = await client.PostAsync(tokenEndpoint, new FormUrlEncodedContent(requestBody), cancellationToken);
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Token exchange failed: {Response}", responseContent);
            throw new Exception($"Token exchange failed: {response.StatusCode}");
        }

        var tokenResponse = System.Text.Json.JsonSerializer.Deserialize<TokenResponse>(responseContent);
        if (tokenResponse?.IdToken == null)
            throw new Exception("No ID token returned");

        // Parse ID Token
        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(tokenResponse.IdToken))
            throw new Exception("Invalid ID token format");

        var jwtToken = handler.ReadJwtToken(tokenResponse.IdToken);
        
        var email = jwtToken.Claims.FirstOrDefault(c => c.Type == "email" || c.Type == "upn" || c.Type == "preferred_username")?.Value;
        var name = jwtToken.Claims.FirstOrDefault(c => c.Type == "name" || c.Type == "given_name")?.Value;

        if (!string.IsNullOrEmpty(ssoConfig.UserInfoEndpoint) && !string.IsNullOrEmpty(tokenResponse.AccessToken))
        {
            try
            {
                var userInfoClient = _httpClientFactory.CreateClient();
                userInfoClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenResponse.AccessToken);
                var userInfoRes = await userInfoClient.GetAsync(ssoConfig.UserInfoEndpoint, cancellationToken);
                if (userInfoRes.IsSuccessStatusCode)
                {
                    var userJson = await userInfoRes.Content.ReadAsStringAsync(cancellationToken);
                    using var doc = System.Text.Json.JsonDocument.Parse(userJson);
                    var root = doc.RootElement;
                    
                    if (root.TryGetProperty("email", out var emailProp)) email = emailProp.GetString();
                    if (root.TryGetProperty("name", out var nameProp)) name = nameProp.GetString();
                    if (name == null && root.TryGetProperty("given_name", out var gn)) name = gn.GetString();
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to fetch UserInfo");
            }
        }

        if (string.IsNullOrEmpty(email))
            throw new Exception("Email claim not found in ID token or UserInfo");

        return new SSOUserInfo
        {
            Email = email,
            Name = name ?? email,
            Username = email,
            IdToken = tokenResponse.IdToken
        };
    }

    private class TokenResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("id_token")]
        public string? IdToken { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }
    }
}
