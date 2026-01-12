using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.Interfaces;
using ZCEP.Infrastructure.Data;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<ZCepDbContext>(options =>
        {
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(ZCepDbContext).Assembly.FullName);
                    npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                })
                .ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });

        // Services
        services.AddScoped<IAssetService, AssetService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IScanService, ScanService>();
        services.AddScoped<INmapService, NmapService>();
        services.AddScoped<IOpenVasService, OpenVasService>();
        services.AddScoped<IZapService, ZapService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IScanSchedulerService, ScanSchedulerService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDbSeederService, DbSeederService>();

        // Configuration
        services.Configure<OpenVasConfig>(configuration.GetSection("OpenVAS"));
        services.Configure<ZapConfig>(configuration.GetSection("ZAP"));
        services.Configure<JwtConfig>(configuration.GetSection("JWT"));
        services.Configure<NotificationConfig>(configuration.GetSection("Notifications"));
        services.Configure<SSOConfig>(configuration.GetSection("SSO"));
        services.Configure<OpenAiConfig>(configuration.GetSection("OpenAI"));
        
        // AI Service
        services.AddScoped<IAiService, AiService>();
        
        // Bulk Scan Service
        services.AddScoped<IBulkScanService, BulkScanJobService>();
        services.AddScoped<ScanExecutorJob>();
        services.Configure<ScanningConfig>(configuration.GetSection("Scanning"));
        
        // Multi-tenancy Service
        services.AddScoped<ITenantService, TenantService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddMemoryCache();
        services.AddScoped<ISettingsService, SettingsService>();
        
        // SSO Service
        services.AddScoped<ISSOService, SSOService>();
        
        // Static Code Analysis
        services.AddScoped<ISemgrepService, SemgrepService>();
        services.AddScoped<ISonarQubeService, SonarQubeService>();
        
        // HTTP clients for scanners
        services.AddHttpClient("OpenVAS");
        services.AddHttpClient("ZAP");
        services.AddHttpClient("OpenAI");

        return services;
    }
}
