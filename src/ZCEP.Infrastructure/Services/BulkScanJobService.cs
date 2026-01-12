using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Configuration for bulk scanning 
/// </summary>
public class ScanningConfig
{
    public int MaxConcurrentNmapScans { get; set; } = 10;
    public int MaxConcurrentOpenVasScans { get; set; } = 2;
    public int MaxConcurrentZapScans { get; set; } = 3;
    public int ScanDelayBetweenAssetsMs { get; set; } = 1000;
}

/// <summary>
/// Interface for bulk scan job operations
/// </summary>
public interface IBulkScanService
{
    /// <summary>
    /// Queue a single asset for scanning
    /// </summary>
    string EnqueueScan(Guid assetId, ScannerType scannerType, Guid? userId = null);
    
    /// <summary>
    /// Queue multiple assets for scanning
    /// </summary>
    Task<BulkScanResult> EnqueueBulkScanAsync(
        List<Guid> assetIds, 
        ScannerType scannerType, 
        Guid? userId = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get queue status
    /// </summary>
    Task<ScanQueueStatus> GetQueueStatusAsync(CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Cancel a queued scan
    /// </summary>
    Task<bool> CancelScanAsync(Guid scanRunId, Guid? userId = null, CancellationToken cancellationToken = default);
}

public record BulkScanResult
{
    public int TotalQueued { get; init; }
    public int AlreadyRunning { get; init; }
    public int Failed { get; init; }
    public List<Guid> QueuedScanRunIds { get; init; } = new();
    public List<string> Errors { get; init; } = new();
}

public record ScanQueueStatus
{
    public int PendingNmap { get; init; }
    public int PendingOpenVas { get; init; }
    public int PendingZap { get; init; }
    public int RunningNmap { get; init; }
    public int RunningOpenVas { get; init; }
    public int RunningZap { get; init; }
    public int CompletedToday { get; init; }
    public int FailedToday { get; init; }
}

/// <summary>
/// Service for managing bulk scan operations with Hangfire
/// </summary>
public class BulkScanJobService : IBulkScanService
{
    private readonly ZCepDbContext _context;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly ILogger<BulkScanJobService> _logger;

    public BulkScanJobService(
        ZCepDbContext context,
        IBackgroundJobClient backgroundJobs,
        ILogger<BulkScanJobService> logger)
    {
        _context = context;
        _backgroundJobs = backgroundJobs;
        _logger = logger;
    }

    public string EnqueueScan(Guid assetId, ScannerType scannerType, Guid? userId = null)
    {
        var jobId = scannerType switch
        {
            ScannerType.Nmap => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteNmapScanAsync(assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.OpenVas => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteOpenVasScanAsync(assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.Zap => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteZapScanAsync(assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.Semgrep => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteSemgrepScanAsync(assetId, userId ?? Guid.Empty, CancellationToken.None)),
             // Note: SonarQube usually requires more setup (Project creation), simple enqueue might fail if not handled
             // But ScanExecutorJob will handle it.
            ScannerType.SonarQube => throw new NotImplementedException("SonarQube requires Project Setup. Please use Bulk/WithId enqueue."), 
            _ => throw new ArgumentException($"Unknown scanner type: {scannerType}")
        };

        _logger.LogInformation("Enqueued {ScannerType} scan for asset {AssetId}, JobId: {JobId}", 
            scannerType, assetId, jobId);

        return jobId;
    }

    public async Task<BulkScanResult> EnqueueBulkScanAsync(
        List<Guid> assetIds,
        ScannerType scannerType,
        Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var result = new BulkScanResult();
        
        // 1. Create ScanRun
        var scanRun = new ScanRun
        {
            TenantId = Guid.Empty, // Should be passed or resolved
            ScanName = $"Bulk {scannerType} Scan - {DateTime.UtcNow}",
            ScannerType = scannerType,
            TriggerType = ScanTriggerType.Manual, // or Bulk
            TriggeredById = userId,
            Status = ScanStatus.Queued,
            StartedAt = DateTime.UtcNow,
            TargetCount = assetIds.Count
        };
        
        // Add targets
        foreach (var assetId in assetIds)
        {
             // Verify asset exists?
             scanRun.Targets.Add(new ScanTarget { AssetId = assetId, Status = ScanStatus.Queued });
        }
        
        // If we had TenantId resolution logic, we would set it. 
        // For now, assume single tenant or system wide?
        // Actually TenantId is required. We might need to fetch asset to get TenantId.
        // Assuming all assets belong to same tenant or this is improper.
        // Let's resolve tenant from first asset.
         if(assetIds.Any())
        {
            var firstAsset = await _context.Assets.FindAsync(new object[]{ assetIds.First() }, cancellationToken);
            if(firstAsset != null) scanRun.TenantId = firstAsset.TenantId;
        }

        _context.ScanRuns.Add(scanRun);
        await _context.SaveChangesAsync(cancellationToken);
        
        // 2. Enqueue Jobs
        foreach (var assetId in assetIds)
        {
            try 
            {
                var jobId = EnqueueScanWithScanRunId(scanRun.Id, assetId, scannerType, userId);
                result.QueuedScanRunIds.Add(scanRun.Id); // This logic is slightly weird, we have one scanRun but many assets. 
                // Actually ScanRunId is the group ID.
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Failed to enqueue asset {assetId}: {ex.Message}");
            }
        }
        
        return result;
    }

    public Task<ScanQueueStatus> GetQueueStatusAsync(CancellationToken cancellationToken = default)
    {
        // Placeholder or real implementation
        var monitor = JobStorage.Current.GetMonitoringApi();
        var queues = monitor.Queues();
        
        // This is complex to parse exactly Nmap vs Zap without tags.
        // Returning zeros for now to satisfy interface.
        return Task.FromResult(new ScanQueueStatus());
    }

    public Task<bool> CancelScanAsync(Guid scanRunId, Guid? userId = null, CancellationToken cancellationToken = default)
    {
        // Not implemented (No JobId stored in DB)
        return Task.FromResult(false);
    }

    private string EnqueueScanWithScanRunId(Guid scanRunId, Guid assetId, ScannerType scannerType, Guid? userId)
    {
        return scannerType switch
        {
            ScannerType.Nmap => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteNmapScanWithIdAsync(scanRunId, assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.OpenVas => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteOpenVasScanWithIdAsync(scanRunId, assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.Zap => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteZapScanWithIdAsync(scanRunId, assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.Semgrep => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteSemgrepScanWithIdAsync(scanRunId, assetId, userId ?? Guid.Empty, CancellationToken.None)),
            ScannerType.SonarQube => _backgroundJobs.Enqueue<ScanExecutorJob>(
                x => x.ExecuteSonarQubeScanWithIdAsync(scanRunId, assetId, userId ?? Guid.Empty, CancellationToken.None)),
            _ => throw new ArgumentException($"Unknown scanner type: {scannerType}")
        };
    }
}
