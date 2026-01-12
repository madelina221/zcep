using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Request to schedule a recurring scan
/// </summary>
public class ScheduledScanRequest
{
    public string? JobName { get; set; }
    public Guid AssetId { get; set; }
    public ScannerType ScannerType { get; set; }
    public Guid UserId { get; set; }
    public string CronExpression { get; set; } = string.Empty;
}

/// <summary>
/// Info about a scheduled job
/// </summary>
public class ScheduledJobInfo
{
    public string JobId { get; set; } = string.Empty;
    public string JobName { get; set; } = string.Empty;
    public string CronExpression { get; set; } = string.Empty;
    public DateTime? NextExecution { get; set; }
    public DateTime? LastExecution { get; set; }
}

/// <summary>
/// Interface for scan scheduling service
/// </summary>
public interface IScanSchedulerService
{
    Task<string> ScheduleAssetScanAsync(Guid assetId, ScannerType scannerType, Guid userId, CancellationToken cancellationToken = default);
    Task<string> ScheduleProfileScanAsync(Guid profileId, Guid userId, CancellationToken cancellationToken = default);
    Task<string> ScheduleRecurringScanAsync(ScheduledScanRequest request, CancellationToken cancellationToken = default);
    Task RemoveRecurringScanAsync(string jobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ScheduledJobInfo>> GetScheduledJobsAsync(CancellationToken cancellationToken = default);
    Task SyncGlobalSchedulesAsync(CancellationToken cancellationToken = default);
}

// ... records ...

public class ScanSchedulerService : IScanSchedulerService
{
    private readonly ZCepDbContext _context;
    private readonly ISettingsService _settingsService;
    private readonly INmapService _nmapService;
    private readonly IOpenVasService _openVasService;
    private readonly IZapService _zapService;
    private readonly IBackgroundJobClient _backgroundJobClient;
    private readonly IRecurringJobManager _recurringJobManager;
    private readonly ILogger<ScanSchedulerService> _logger;

    public ScanSchedulerService(
        ZCepDbContext context,
        ISettingsService settingsService,
        INmapService nmapService,
        IOpenVasService openVasService,
        IZapService zapService,
        IBackgroundJobClient backgroundJobClient,
        IRecurringJobManager recurringJobManager,
        ILogger<ScanSchedulerService> logger)
    {
        _context = context;
        _settingsService = settingsService;
        _nmapService = nmapService;
        _openVasService = openVasService;
        _zapService = zapService;
        _backgroundJobClient = backgroundJobClient;
        _recurringJobManager = recurringJobManager;
        _logger = logger;
    }

    // ... existing methods (ScheduleAssetScanAsync, ScheduleProfileScanAsync, etc.) ...
    
    public async Task SyncGlobalSchedulesAsync(CancellationToken cancellationToken = default)
    {
        var autoSchedule = await _settingsService.GetValueAsync("scanning", "autoScheduleEnabled", true, cancellationToken);
        
        if (!autoSchedule)
        {
            _recurringJobManager.RemoveIfExists("global-nmap-daily");
            _recurringJobManager.RemoveIfExists("global-zap-weekly");
            _logger.LogInformation("Global auto-scheduling disabled, removed jobs.");
            return;
        }

        var nmapTime = await _settingsService.GetValueAsync("scanning", "dailyNmapTime", "00:00", cancellationToken);
        var zapDay = await _settingsService.GetValueAsync("scanning", "weeklyZapDay", "monday", cancellationToken);
        var zapTime = await _settingsService.GetValueAsync("scanning", "weeklyZapTime", "02:00", cancellationToken);

        // Parse times (HH:mm)
        var nmapCron = $"0 {int.Parse(nmapTime.Split(':')[1])} {int.Parse(nmapTime.Split(':')[0])} * * *"; // Minute Hour * * *
        
        // Convert day name to cron (0=Sun, 1=Mon, etc.)
        // This is a simplified mapping, might need more robust parsing
        var dayMap = new Dictionary<string, int>
        {
            {"sunday", 0}, {"monday", 1}, {"tuesday", 2}, {"wednesday", 3}, {"thursday", 4}, {"friday", 5}, {"saturday", 6}
        };
        var dow = dayMap.ContainsKey(zapDay.ToLower()) ? dayMap[zapDay.ToLower()] : 1;
        
        var zapCron = $"0 {int.Parse(zapTime.Split(':')[1])} {int.Parse(zapTime.Split(':')[0])} * * {dow}";

        // Add/Update Jobs
        // Assuming we have a BulkScanService or similar to run scan for ALL assets. 
        // Since we don't have a "ScanAll" method exposed here, I will leave a placeholder logging for now
        // OR better, create a method here private SyncScanAllAsync(ScannerType type)
        
        _recurringJobManager.AddOrUpdate(
            "global-nmap-daily",
            () => ExecuteGlobalScanAsync(ScannerType.Nmap, CancellationToken.None),
            nmapCron);

        _recurringJobManager.AddOrUpdate(
            "global-zap-weekly",
            () => ExecuteGlobalScanAsync(ScannerType.Zap, CancellationToken.None),
            zapCron);
            
        _logger.LogInformation("Synced global schedules: Nmap at {NmapTime}, ZAP on {ZapDay} at {ZapTime}", nmapTime, zapDay, zapTime);
    }
    
    [AutomaticRetry(Attempts = 1)]
    public async Task ExecuteGlobalScanAsync(ScannerType scannerType, CancellationToken cancellationToken)
    {
        // Fetch all active assets compatible with the scanner
        // This logic should ideally be in a domain service, but implementing here for speed
        var query = _context.Assets.AsQueryable();
        
        if (scannerType == ScannerType.Zap)
            query = query.Where(a => a.AssetType == AssetType.Web);
        else if (scannerType == ScannerType.Nmap)
             query = query.Where(a => a.AssetType == AssetType.Server || a.AssetType == AssetType.Network || a.AssetType == AssetType.Database);
             
        var assetIds = await query.Where(a => a.IsActive).Select(a => a.Id).ToListAsync(cancellationToken);
        
        _logger.LogInformation("Starting global {Scanner} scan for {Count} assets", scannerType, assetIds.Count);
        
        var userId = Guid.Empty; // System user
        
        foreach (var assetId in assetIds)
        {
            // Enqueue individual jobs to avoid long running job
            if (scannerType == ScannerType.Nmap)
                _backgroundJobClient.Enqueue(() => ExecuteNmapScanAsync(assetId, userId, CancellationToken.None));
            else if (scannerType == ScannerType.Zap)
                _backgroundJobClient.Enqueue(() => ExecuteZapScanAsync(assetId, userId, CancellationToken.None));
        }
    }
    
    // ... existing ExecuteNmapScanAsync etc ...

    /// <summary>
    /// Schedule immediate scan for an asset
    /// </summary>
    public Task<string> ScheduleAssetScanAsync(Guid assetId, ScannerType scannerType, Guid userId, CancellationToken cancellationToken = default)
    {
        var jobId = scannerType switch
        {
            ScannerType.Nmap => _backgroundJobClient.Enqueue(() => ExecuteNmapScanAsync(assetId, userId, CancellationToken.None)),
            ScannerType.OpenVas => _backgroundJobClient.Enqueue(() => ExecuteOpenVasScanAsync(assetId, userId, CancellationToken.None)),
            ScannerType.Zap => _backgroundJobClient.Enqueue(() => ExecuteZapScanAsync(assetId, userId, CancellationToken.None)),
            _ => throw new ArgumentException($"Unsupported scanner type: {scannerType}")
        };

        _logger.LogInformation("Scheduled {Scanner} scan for asset {AssetId}, job: {JobId}", scannerType, assetId, jobId);

        return Task.FromResult(jobId);
    }

    /// <summary>
    /// Schedule scan for all assets in a profile
    /// </summary>
    public async Task<string> ScheduleProfileScanAsync(Guid profileId, Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await _context.ScanProfiles
            .Include(p => p.Assets.Where(a => a.IsActive))
            .FirstOrDefaultAsync(p => p.Id == profileId && p.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException($"Profile {profileId} not found");

        var jobId = _backgroundJobClient.Enqueue(() => ExecuteProfileScanAsync(profileId, userId, CancellationToken.None));

        _logger.LogInformation(
            "Scheduled profile scan for {ProfileName} with {AssetCount} assets, job: {JobId}",
            profile.Name, profile.Assets.Count, jobId);

        return jobId;
    }

    /// <summary>
    /// Schedule recurring scan
    /// </summary>
    public Task<string> ScheduleRecurringScanAsync(ScheduledScanRequest request, CancellationToken cancellationToken = default)
    {
        var jobId = request.JobName ?? $"scan_{request.AssetId}_{request.ScannerType}";

        switch (request.ScannerType)
        {
            case ScannerType.Nmap:
                _recurringJobManager.AddOrUpdate(
                    jobId,
                    () => ExecuteNmapScanAsync(request.AssetId, request.UserId, CancellationToken.None),
                    request.CronExpression);
                break;

            case ScannerType.OpenVas:
                _recurringJobManager.AddOrUpdate(
                    jobId,
                    () => ExecuteOpenVasScanAsync(request.AssetId, request.UserId, CancellationToken.None),
                    request.CronExpression);
                break;

            case ScannerType.Zap:
                _recurringJobManager.AddOrUpdate(
                    jobId,
                    () => ExecuteZapScanAsync(request.AssetId, request.UserId, CancellationToken.None),
                    request.CronExpression);
                break;
        }

        _logger.LogInformation(
            "Scheduled recurring {Scanner} scan for asset {AssetId}, cron: {Cron}, job: {JobId}",
            request.ScannerType, request.AssetId, request.CronExpression, jobId);

        return Task.FromResult(jobId);
    }

    /// <summary>
    /// Remove recurring scan
    /// </summary>
    public Task RemoveRecurringScanAsync(string jobId, CancellationToken cancellationToken = default)
    {
        _recurringJobManager.RemoveIfExists(jobId);
        _logger.LogInformation("Removed recurring job: {JobId}", jobId);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Get all scheduled jobs
    /// </summary>
    public Task<IReadOnlyList<ScheduledJobInfo>> GetScheduledJobsAsync(CancellationToken cancellationToken = default)
    {
        // Note: Accessing recurring jobs list requires scanning Hangfire storage
        // For now, return empty list - implement with direct DB query if needed
        var jobs = new List<ScheduledJobInfo>();
        
        try
        {
            using var connection = JobStorage.Current.GetConnection();
            var recurringJobIds = connection.GetAllItemsFromSet("recurring-jobs");
            
            foreach (var jobId in recurringJobIds)
            {
                var hashKey = $"recurring-job:{jobId}";
                var jobData = connection.GetAllEntriesFromHash(hashKey);
                
                if (jobData != null && jobData.TryGetValue("Cron", out var cron))
                {
                    jobs.Add(new ScheduledJobInfo
                    {
                        JobId = jobId,
                        JobName = jobId,
                        CronExpression = cron,
                        NextExecution = jobData.TryGetValue("NextExecution", out var next) 
                            ? DateTime.TryParse(next, out var dt) ? dt : null 
                            : null,
                        LastExecution = jobData.TryGetValue("LastExecution", out var last)
                            ? DateTime.TryParse(last, out var lt) ? lt : null
                            : null
                    });
                }
            }
        }
        catch (Exception)
        {
            // Storage not initialized yet
        }

        return Task.FromResult<IReadOnlyList<ScheduledJobInfo>>(jobs);
    }

    // Job execution methods (must be public for Hangfire)

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteNmapScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing scheduled Nmap scan for asset: {AssetId}", assetId);
        await _nmapService.ExecuteScanAsync(assetId, userId, cancellationToken);
    }

    [AutomaticRetry(Attempts = 1)]
    public async Task ExecuteOpenVasScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing scheduled OpenVAS scan for asset: {AssetId}", assetId);
        await _openVasService.ExecuteScanAsync(assetId, userId, cancellationToken);
    }

    [AutomaticRetry(Attempts = 1)]
    public async Task ExecuteZapScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing scheduled ZAP scan for asset: {AssetId}", assetId);
        await _zapService.ExecuteScanAsync(assetId, userId, cancellationToken);
    }

    [AutomaticRetry(Attempts = 2)]
    public async Task ExecuteProfileScanAsync(Guid profileId, Guid userId, CancellationToken cancellationToken)
    {
        var profile = await _context.ScanProfiles
            .Include(p => p.Assets.Where(a => a.IsActive))
            .FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken);

        if (profile == null) return;

        _logger.LogInformation("Executing profile scan: {ProfileName}", profile.Name);

        foreach (var asset in profile.Assets)
        {
            try
            {
                switch (profile.ScannerType)
                {
                    case ScannerType.Nmap:
                        await _nmapService.ExecuteScanAsync(asset.Id, userId, cancellationToken);
                        break;
                    case ScannerType.OpenVas:
                        await _openVasService.ExecuteScanAsync(asset.Id, userId, cancellationToken);
                        break;
                    case ScannerType.Zap:
                        await _zapService.ExecuteScanAsync(asset.Id, userId, cancellationToken);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to scan asset {AssetId} in profile {ProfileId}", asset.Id, profileId);
            }
        }
    }
}


/// <summary>
/// Predefined cron expressions
/// </summary>
public static class ScanCronExpressions
{
    public const string EveryHour = "0 * * * *";
    public const string Every6Hours = "0 */6 * * *";
    public const string Daily2AM = "0 2 * * *";
    public const string Daily3AM = "0 3 * * *";
    public const string WeeklyMonday = "0 2 * * 1";
    public const string WeeklySunday = "0 3 * * 0";
    public const string Monthly1st = "0 2 1 * *";
    public const string Quarterly = "0 2 1 */3 *";
}
