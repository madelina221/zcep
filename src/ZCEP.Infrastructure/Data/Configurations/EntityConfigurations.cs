using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZCEP.Domain.Entities;

namespace ZCEP.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Username)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Email)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.DisplayName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Department)
            .HasMaxLength(100);

        builder.Property(x => x.SsoId)
            .HasMaxLength(255);

        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasIndex(x => x.SsoId).IsUnique();
        builder.HasIndex(x => x.Role);
    }
}

public class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.ToTable("assets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Hostname)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.OwnerUnit)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.OwnerTeam)
            .HasMaxLength(100);

        builder.Property(x => x.OwnerEmail)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(x => x.CmdbSyncId)
            .HasMaxLength(100);

        builder.Property(x => x.TechnologyStack)
            .HasColumnType("jsonb");

        builder.HasIndex(x => x.Hostname);
        builder.HasIndex(x => x.Environment);
        builder.HasIndex(x => x.Criticality);
        builder.HasIndex(x => x.OwnerEmail);
        builder.HasIndex(x => x.IsActive);

        builder.HasOne(x => x.ScanProfile)
            .WithMany(x => x.Assets)
            .HasForeignKey(x => x.ScanProfileId);

        builder.HasOne(x => x.CreatedBy)
            .WithMany(x => x.CreatedAssets)
            .HasForeignKey(x => x.CreatedById);
    }
}

public class ScanProfileConfiguration : IEntityTypeConfiguration<ScanProfile>
{
    public void Configure(EntityTypeBuilder<ScanProfile> builder)
    {
        builder.ToTable("scan_profiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.ScanPolicy)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(x => x.AllowedTimeWindows)
            .HasColumnType("jsonb");

        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.ScannerType);
    }
}

public class ScanRunConfiguration : IEntityTypeConfiguration<ScanRun>
{
    public void Configure(EntityTypeBuilder<ScanRun> builder)
    {
        builder.ToTable("scan_runs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ScanName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.RunnerNode)
            .HasMaxLength(100);

        builder.Property(x => x.RawOutputPath)
            .HasMaxLength(500);

        builder.HasIndex(x => x.ScannerType);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.StartedAt);

        builder.HasOne(x => x.TriggeredBy)
            .WithMany(x => x.TriggeredScans)
            .HasForeignKey(x => x.TriggeredById);

        builder.HasOne(x => x.ScanProfile)
            .WithMany(x => x.ScanRuns)
            .HasForeignKey(x => x.ScanProfileId);
    }
}

public class ScanTargetConfiguration : IEntityTypeConfiguration<ScanTarget>
{
    public void Configure(EntityTypeBuilder<ScanTarget> builder)
    {
        builder.ToTable("scan_targets");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TargetUrl)
            .HasMaxLength(500);

        builder.HasIndex(x => new { x.ScanRunId, x.AssetId }).IsUnique();

        builder.HasOne(x => x.ScanRun)
            .WithMany(x => x.Targets)
            .HasForeignKey(x => x.ScanRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Asset)
            .WithMany(x => x.ScanTargets)
            .HasForeignKey(x => x.AssetId);
    }
}

public class FindingConfiguration : IEntityTypeConfiguration<Finding>
{
    public void Configure(EntityTypeBuilder<Finding> builder)
    {
        builder.ToTable("findings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FindingHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.VulnerabilityId)
            .HasMaxLength(100);

        builder.Property(x => x.Endpoint)
            .HasMaxLength(500);

        builder.Property(x => x.Parameter)
            .HasMaxLength(200);

        builder.Property(x => x.Method)
            .HasMaxLength(10);

        builder.Property(x => x.CvssVector)
            .HasMaxLength(100);

        builder.Property(x => x.CvssScore)
            .HasPrecision(3, 1);

        builder.Property(x => x.RiskScore)
            .HasPrecision(4, 1);

        builder.Property(x => x.AiAnalysis)
            .HasColumnType("jsonb");

        builder.HasIndex(x => x.FindingHash).IsUnique();
        builder.HasIndex(x => x.AssetId);
        builder.HasIndex(x => x.Severity);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.VulnerabilityId);
        builder.HasIndex(x => x.FirstSeenAt);
        builder.HasIndex(x => x.RiskScore);

        builder.HasOne(x => x.ScanRun)
            .WithMany(x => x.Findings)
            .HasForeignKey(x => x.ScanRunId);

        builder.HasOne(x => x.Asset)
            .WithMany(x => x.Findings)
            .HasForeignKey(x => x.AssetId);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.EntityType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.UserAgent)
            .HasMaxLength(500);

        builder.Property(x => x.RequestId)
            .HasMaxLength(100);

        builder.Property(x => x.OldValues)
            .HasColumnType("jsonb");

        builder.Property(x => x.NewValues)
            .HasColumnType("jsonb");

        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.Action);
        builder.HasIndex(x => new { x.EntityType, x.EntityId });
        builder.HasIndex(x => x.CreatedAt);

        builder.HasOne(x => x.User)
            .WithMany(x => x.AuditLogs)
            .HasForeignKey(x => x.UserId);
    }
}
