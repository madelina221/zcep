using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.BackgroundServices;

public class ScanScheduleInitializer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScanScheduleInitializer> _logger;

    public ScanScheduleInitializer(
        IServiceProvider serviceProvider,
        ILogger<ScanScheduleInitializer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Initializing scan schedules...");

        using var scope = _serviceProvider.CreateScope();
        var scheduler = scope.ServiceProvider.GetRequiredService<IScanSchedulerService>();

        try
        {
            await scheduler.SyncGlobalSchedulesAsync(stoppingToken);
            _logger.LogInformation("Scan schedules initialized successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize scan schedules.");
        }
    }
}
