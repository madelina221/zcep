using ZCEP.Domain.Common;

namespace ZCEP.Domain.Entities;

public class TenantSSOConfig : SoftDeletableEntity
{
    public Guid TenantId { get; set; }
    public string ProviderType { get; set; } = "OIDC"; // OIDC, SAML2
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>
    /// Comma-separated list of email domains allowed for JIT provisioning (e.g. "zorlu.com, vestel.com.tr")
    /// </summary>
    public string? AllowedEmailDomains { get; set; }
    public string Authority { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string? MetadataUrl { get; set; }
    
    // Custom Endpoints (Optional Override)
    public string? AuthorizationEndpoint { get; set; }
    public string? TokenEndpoint { get; set; }
    public string? UserInfoEndpoint { get; set; }
    public string? Scope { get; set; }
    public string? LogoutEndpoint { get; set; }
    
    // Navigation property
    public virtual Tenant? Tenant { get; set; }
}
