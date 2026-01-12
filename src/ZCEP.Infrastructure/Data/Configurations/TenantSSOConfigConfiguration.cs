using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZCEP.Domain.Entities;

namespace ZCEP.Infrastructure.Data.Configurations;

public class TenantSSOConfigConfiguration : IEntityTypeConfiguration<TenantSSOConfig>
{
    public void Configure(EntityTypeBuilder<TenantSSOConfig> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DisplayName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.ProviderType)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(x => x.Authority)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.ClientId)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.ClientSecret)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.MetadataUrl)
            .HasMaxLength(500);

        // One Tenant can have multiple SSO Configs? 
        // Usually one primary, but let's allow multiple for flexibility or strictly 1:1?
        // Let's assume 1:1 or 1:Many.
        // For now, let's keep it simple.
        
        builder.HasOne(x => x.Tenant)
            .WithMany() // Assuming Tenant doesn't explicitly list SSO Configs yet
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
            
        builder.ToTable("TenantSSOConfigs");
    }
}
