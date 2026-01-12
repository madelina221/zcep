using Microsoft.EntityFrameworkCore;
using ZCEP.Domain.Entities;

namespace ZCEP.Infrastructure.Data;

public class ZCepDbContext : DbContext
{
    private Guid? _currentTenantId;
    
    public ZCepDbContext(DbContextOptions<ZCepDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Set the current tenant for query filtering
    /// </summary>
    public void SetTenant(Guid tenantId)
    {
        _currentTenantId = tenantId;
    }
    
    // Multi-tenancy
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<TenantSSOConfig> TenantSSOConfigs => Set<TenantSSOConfig>();
    
    // Core entities
    public DbSet<User> Users => Set<User>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<ScanProfile> ScanProfiles => Set<ScanProfile>();
    public DbSet<ScanRun> ScanRuns => Set<ScanRun>();
    public DbSet<ScanTarget> ScanTargets => Set<ScanTarget>();
    public DbSet<Finding> Findings => Set<Finding>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Settings> Settings => Set<Settings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ZCepDbContext).Assembly);

        // PostgreSQL-specific configurations
        modelBuilder.HasPostgresEnum<Domain.Enums.AssetType>();
        modelBuilder.HasPostgresEnum<Domain.Enums.EnvironmentType>();
        modelBuilder.HasPostgresEnum<Domain.Enums.CriticalityLevel>();
        modelBuilder.HasPostgresEnum<Domain.Enums.ScannerType>();
        modelBuilder.HasPostgresEnum<Domain.Enums.ScanTriggerType>();
        modelBuilder.HasPostgresEnum<Domain.Enums.ScanStatus>();
        modelBuilder.HasPostgresEnum<Domain.Enums.FindingSeverity>();
        modelBuilder.HasPostgresEnum<Domain.Enums.FindingStatus>();
        modelBuilder.HasPostgresEnum<Domain.Enums.UserRole>();
        modelBuilder.HasPostgresEnum<Domain.Enums.TenantStatus>();
        modelBuilder.HasPostgresEnum<Domain.Enums.TenantPlan>();
        modelBuilder.HasPostgresEnum<Domain.Enums.SubscriptionStatus>();
        
        // Tenant unique constraints
        modelBuilder.Entity<Tenant>()
            .HasIndex(t => t.Subdomain)
            .IsUnique();
            
        modelBuilder.Entity<Tenant>()
            .HasIndex(t => t.CustomDomain)
            .IsUnique()
            .HasFilter("\"CustomDomain\" IS NOT NULL");

        // TenantId indexes for performance
        modelBuilder.Entity<Asset>().HasIndex(e => e.TenantId);
        modelBuilder.Entity<User>().HasIndex(e => e.TenantId);
        modelBuilder.Entity<ScanRun>().HasIndex(e => e.TenantId);
        modelBuilder.Entity<Finding>().HasIndex(e => e.TenantId);
        modelBuilder.Entity<ScanProfile>().HasIndex(e => e.TenantId);
        
        // Global query filters for multi-tenancy
        // These filters are applied automatically to all queries
        modelBuilder.Entity<Asset>()
            .HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId);
        modelBuilder.Entity<User>()
            .HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId);
        modelBuilder.Entity<ScanRun>()
            .HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId);
        modelBuilder.Entity<Finding>()
            .HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId);
        modelBuilder.Entity<ScanProfile>()
            .HasQueryFilter(e => _currentTenantId == null || e.TenantId == _currentTenantId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Auto-update UpdatedAt timestamp
        foreach (var entry in ChangeTracker.Entries<Domain.Common.BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
