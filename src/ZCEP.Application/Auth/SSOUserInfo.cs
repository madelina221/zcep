namespace ZCEP.Application.Auth;

/// <summary>
/// Information retrieved from SSO provider
/// </summary>
public class SSOUserInfo
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? GivenName { get; set; }
    public string? FamilyName { get; set; }
    public string? Department { get; set; }
    public string? Company { get; set; }
    public string? Role { get; set; }
    public string? IdToken { get; set; }
}
