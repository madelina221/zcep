using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Database seeding service for initial data
/// </summary>
public interface IDbSeederService
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of database seeder
/// </summary>
public class DbSeederService : IDbSeederService
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<DbSeederService> _logger;

    public DbSeederService(ZCepDbContext context, ILogger<DbSeederService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedAdminUserAsync(cancellationToken);
        await SeedZorluTenantAsync(cancellationToken);
        await SeedDefaultScanProfileAsync(cancellationToken);
    }

    private async Task SeedAdminUserAsync(CancellationToken cancellationToken)
    {
        const string adminUsername = "admin";
        
        var adminExists = await _context.Users
            .AnyAsync(u => u.Username == adminUsername, cancellationToken);

        if (!adminExists)
        {
            var adminUser = new User
            {
                Id = Guid.NewGuid(),
                Username = adminUsername,
                Email = "admin@zcep.local",
                DisplayName = "System Administrator",
                Role = UserRole.PlatformAdmin, // Correct enum value
                Department = "Security",
                PasswordHash = HashPassword("Admin123!"), // Default password - CHANGE IN PRODUCTION
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Users.Add(adminUser);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Admin user created: {Username}", adminUsername);
        }
        else
        {
            _logger.LogInformation("Admin user already exists");
        }
    }

    private async Task SeedDefaultScanProfileAsync(CancellationToken cancellationToken)
    {
        const string defaultProfileName = "Default Quick Scan";
        
        var profileExists = await _context.ScanProfiles
            .AnyAsync(p => p.Name == defaultProfileName, cancellationToken); // Correct property name

        if (!profileExists)
        {
            var profile = new ScanProfile
            {
                Id = Guid.NewGuid(),
                Name = defaultProfileName, // Correct property name
                Description = "Default quick scan profile for basic vulnerability assessment",
                ScannerType = ScannerType.Nmap,
                ScanPolicy = JsonDocument.Parse("{}"),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.ScanProfiles.Add(profile);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Default scan profile created: {ProfileName}", defaultProfileName);
        }
    }

    private async Task SeedZorluTenantAsync(CancellationToken cancellationToken)
    {
        // 1. Ensure Tenant Exists
        var zorluTenant = await _context.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Subdomain == "zorluholding", cancellationToken);

        if (zorluTenant == null) return;

        // 2. Ensure SSO Config Exists or Update it
        var ssoConfig = await _context.TenantSSOConfigs
             .IgnoreQueryFilters()
             .FirstOrDefaultAsync(c => c.TenantId == zorluTenant.Id, cancellationToken);
        
        if (ssoConfig != null)
        {
            // Update Allowed Domains if empty
            if (string.IsNullOrEmpty(ssoConfig.AllowedEmailDomains))
            {
                ssoConfig.AllowedEmailDomains = "zorlu.com";
                await _context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Updated Zorlu Tenant SSO allowed domains.");
            }
        }
    }

    private static string HashPassword(string password)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(hash);
    }
}
