using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace ZCEP.Api.Controllers;

/// <summary>
/// Tenant onboarding and registration
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class OnboardingController : ControllerBase
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<OnboardingController> _logger;
    private readonly IConfiguration _configuration;

    public OnboardingController(
        ZCepDbContext context,
        ILogger<OnboardingController> logger,
        IConfiguration configuration)
    {
        _context = context;
        _logger = logger;
        _configuration = configuration;
    }

    /// <summary>
    /// Register a new tenant and admin user
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterTenantRequest request, CancellationToken cancellationToken)
    {
        // Validate subdomain
        if (!IsValidSubdomain(request.Subdomain))
        {
            return BadRequest(new { error = "Invalid subdomain format. Use only lowercase letters, numbers, and hyphens." });
        }

        // Check if subdomain is already taken
        var subdomainExists = await _context.Tenants
            .AnyAsync(t => t.Subdomain.ToLower() == request.Subdomain.ToLower(), cancellationToken);

        if (subdomainExists)
        {
            return Conflict(new { error = "Subdomain is already taken" });
        }

        // Check if email is already registered
        var emailExists = await _context.Users
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email.ToLower() == request.AdminEmail.ToLower(), cancellationToken);

        if (emailExists)
        {
            return Conflict(new { error = "Email is already registered" });
        }

        // Create tenant
        var tenant = new Tenant
        {
            Name = request.CompanyName,
            Subdomain = request.Subdomain.ToLower(),
            Status = TenantStatus.Trial,
            Plan = TenantPlan.Free,
            TrialEndsAt = DateTime.UtcNow.AddDays(14), // 14-day trial
            MaxAssets = 5,
            MaxScansPerMonth = 10,
            MaxUsers = 2,
            BillingEmail = request.AdminEmail
        };

        _context.Tenants.Add(tenant);

        // Create admin user
        var user = new User
        {
            TenantId = tenant.Id,
            Username = request.AdminEmail.Split('@')[0],
            Email = request.AdminEmail,
            DisplayName = request.AdminName,
            Role = UserRole.SystemOwner,
            PasswordHash = HashPassword(request.Password)
        };

        _context.Users.Add(user);

        // Create initial subscription
        var subscription = new Subscription
        {
            TenantId = tenant.Id,
            Plan = TenantPlan.Free,
            Status = SubscriptionStatus.Trialing,
            StartDate = DateTime.UtcNow,
            CurrentPeriodStart = DateTime.UtcNow,
            CurrentPeriodEnd = DateTime.UtcNow.AddDays(14),
            TrialEndsAt = DateTime.UtcNow.AddDays(14)
        };

        _context.Subscriptions.Add(subscription);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("New tenant registered: {TenantName} ({Subdomain})", tenant.Name, tenant.Subdomain);

        return Ok(new RegisterTenantResponse
        {
            TenantId = tenant.Id,
            Subdomain = tenant.Subdomain,
            AdminUserId = user.Id,
            TrialEndsAt = tenant.TrialEndsAt,
            Message = $"Successfully registered! Your portal is available at {tenant.Subdomain}.zcep.io"
        });
    }

    /// <summary>
    /// Check if a subdomain is available
    /// </summary>
    [HttpGet("check-subdomain/{subdomain}")]
    [AllowAnonymous]
    public async Task<IActionResult> CheckSubdomain(string subdomain, CancellationToken cancellationToken)
    {
        if (!IsValidSubdomain(subdomain))
        {
            return Ok(new { available = false, reason = "Invalid format" });
        }

        var exists = await _context.Tenants
            .AnyAsync(t => t.Subdomain.ToLower() == subdomain.ToLower(), cancellationToken);

        return Ok(new { available = !exists });
    }

    /// <summary>
    /// Get plans and pricing
    /// </summary>
    [HttpGet("plans")]
    [AllowAnonymous]
    public IActionResult GetPlans()
    {
        var plans = new[]
        {
            new PlanInfo
            {
                Id = "free",
                Name = "Free",
                Description = "Küçük projeler için",
                MonthlyPrice = 0,
                MaxAssets = 5,
                MaxScansPerMonth = 10,
                MaxUsers = 2,
                Features = new[] { "5 varlık", "10 tarama/ay", "E-posta desteği" }
            },
            new PlanInfo
            {
                Id = "starter",
                Name = "Starter",
                Description = "Büyüyen ekipler için",
                MonthlyPrice = 99,
                MaxAssets = 25,
                MaxScansPerMonth = 50,
                MaxUsers = 5,
                Features = new[] { "25 varlık", "50 tarama/ay", "5 kullanıcı", "API erişimi", "Öncelikli destek" }
            },
            new PlanInfo
            {
                Id = "pro",
                Name = "Pro",
                Description = "Profesyonel güvenlik ekipleri için",
                MonthlyPrice = 299,
                MaxAssets = 100,
                MaxScansPerMonth = -1, // Unlimited
                MaxUsers = 20,
                Features = new[] { "100 varlık", "Sınırsız tarama", "20 kullanıcı", "AI analiz", "SSO entegrasyonu", "7/24 destek" }
            },
            new PlanInfo
            {
                Id = "enterprise",
                Name = "Enterprise",
                Description = "Büyük organizasyonlar için",
                MonthlyPrice = -1, // Contact us
                MaxAssets = -1, // Unlimited
                MaxScansPerMonth = -1, // Unlimited
                MaxUsers = -1, // Unlimited
                Features = new[] { "Sınırsız varlık", "Sınırsız tarama", "Sınırsız kullanıcı", "Özel domain", "White-labeling", "Dedike hesap yöneticisi" }
            }
        };

        return Ok(plans);
    }

    private bool IsValidSubdomain(string subdomain)
    {
        if (string.IsNullOrWhiteSpace(subdomain) || subdomain.Length < 3 || subdomain.Length > 30)
            return false;

        // Reserved subdomains
        var reserved = new[] { "www", "app", "api", "admin", "mail", "ftp", "test", "dev", "staging", "demo" };
        if (reserved.Contains(subdomain.ToLower()))
            return false;

        // Only lowercase letters, numbers, and hyphens
        return System.Text.RegularExpressions.Regex.IsMatch(subdomain, @"^[a-z0-9][a-z0-9-]*[a-z0-9]$");
    }

    private string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hashedBytes);
    }
}

// DTOs
public class RegisterTenantRequest
{
    public string CompanyName { get; set; } = string.Empty;
    public string Subdomain { get; set; } = string.Empty;
    public string AdminName { get; set; } = string.Empty;
    public string AdminEmail { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterTenantResponse
{
    public Guid TenantId { get; set; }
    public string Subdomain { get; set; } = string.Empty;
    public Guid AdminUserId { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class PlanInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int MonthlyPrice { get; set; }
    public int MaxAssets { get; set; }
    public int MaxScansPerMonth { get; set; }
    public int MaxUsers { get; set; }
    public string[] Features { get; set; } = Array.Empty<string>();
}
