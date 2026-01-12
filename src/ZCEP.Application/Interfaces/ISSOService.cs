using ZCEP.Application.Auth;

namespace ZCEP.Application.Interfaces;

public interface ISSOService
{
    /// <summary>
    /// Discovers if the user should use SSO and returns the authorization URL if so.
    /// </summary>
    /// <param name="email">User email for Home Realm Discovery</param>
    /// <returns>Authorization URL or null if password login is required</returns>
    Task<string?> GetAuthorizeUrlAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Handles the OIDC callback, exchanges code for token, and returns user info.
    /// </summary>
    /// <param name="code">Authorization code</param>
    /// <param name="tenantId">Tenant ID from state</param>
    /// <returns>User info from ID token</returns>
    Task<SSOUserInfo> HandleCallbackAsync(string code, Guid tenantId, CancellationToken cancellationToken = default);
}
