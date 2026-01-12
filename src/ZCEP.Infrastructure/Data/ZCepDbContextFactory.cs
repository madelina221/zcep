using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ZCEP.Infrastructure.Data;

/// <summary>
/// Design-time DbContext factory for EF Core migrations
/// Uses a fixed connection string for migration generation
/// </summary>
public class ZCepDbContextFactory : IDesignTimeDbContextFactory<ZCepDbContext>
{
    public ZCepDbContext CreateDbContext(string[] args)
    {
        // Use default connection string for design-time migrations
        // This should match the actual database configuration
        var connectionString = "Host=localhost;Database=zcep;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<ZCepDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
        {
            npgsqlOptions.MigrationsAssembly(typeof(ZCepDbContext).Assembly.FullName);
        });

        return new ZCepDbContext(optionsBuilder.Options);
    }
}
