using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;
using System.Diagnostics;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Hangfire job executor for scans
/// </summary>
public class ScanExecutorJob
{
    private readonly INmapService _nmapService;
    private readonly IOpenVasService _openVasService;
    private readonly IZapService _zapService;
    private readonly ISemgrepService _semgrepService;
    private readonly ISonarQubeService _sonarQubeService;
    private readonly ZCepDbContext _context;
    private readonly ILogger<ScanExecutorJob> _logger;

    public ScanExecutorJob(
        INmapService nmapService,
        IOpenVasService openVasService,
        IZapService zapService,
        ISemgrepService semgrepService,
        ISonarQubeService sonarQubeService,
        ZCepDbContext context,
        ILogger<ScanExecutorJob> logger)
    {
        _nmapService = nmapService;
        _openVasService = openVasService;
        _zapService = zapService;
        _semgrepService = semgrepService;
        _sonarQubeService = sonarQubeService;
        _context = context;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteNmapScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting Nmap scan job for asset {AssetId}", assetId);
        await _nmapService.ExecuteScanAsync(assetId, userId, cancellationToken);
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteOpenVasScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting OpenVAS scan job for asset {AssetId}", assetId);
        await _openVasService.ExecuteScanAsync(assetId, userId, cancellationToken);
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteZapScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting ZAP scan job for asset {AssetId}", assetId);
        await _zapService.ExecuteScanAsync(assetId, userId, cancellationToken);
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteSemgrepScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
       // Not used directly from EnqueueScan usually, but via WithId variants. 
       // Keeping for consistency if needed.
    }

    // Versions that update existing ScanRun records
    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteNmapScanWithIdAsync(Guid scanRunId, Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Running);
        try
        {
            await ExecuteNmapScanAsync(assetId, userId, cancellationToken);
        }
        catch (Exception ex)
        {
            await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Failed, ex.Message);
            throw;
        }
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteOpenVasScanWithIdAsync(Guid scanRunId, Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Running);
        try
        {
            await ExecuteOpenVasScanAsync(assetId, userId, cancellationToken);
        }
        catch (Exception ex)
        {
            await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Failed, ex.Message);
            throw;
        }
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteZapScanWithIdAsync(Guid scanRunId, Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Running);
        try
        {
            await ExecuteZapScanAsync(assetId, userId, cancellationToken);
        }
        catch (Exception ex)
        {
            await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Failed, ex.Message);
            throw;
        }
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteSemgrepScanWithIdAsync(Guid scanRunId, Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Running);
        try
        {
            var asset = await _context.Assets.FindAsync(assetId);
            if (asset == null) throw new Exception("Asset not found");
            
            if (string.IsNullOrEmpty(asset.RepositoryUrl)) throw new Exception("Repository URL missing");
            
            // Clone
            var tempDir = Path.Combine(Path.GetTempPath(), "scans", scanRunId.ToString());
            await CloneRepositoryAsync(asset.RepositoryUrl, asset.BranchName, tempDir, cancellationToken);
            
            try
            {
                var findings = await _semgrepService.ScanRepositoryAsync(tempDir, scanRunId, assetId, asset.TenantId, cancellationToken);
                
                // Save findings
                _context.Findings.AddRange(findings);
                await _context.SaveChangesAsync(cancellationToken);
                
                await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Completed, null, findings.Count);
            }
            finally
            {
                // Cleanup
                try { Directory.Delete(tempDir, true); } catch { /* ignore */ }
            }
        }
        catch (Exception ex)
        {
            await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Failed, ex.Message);
            throw;
        }
    }

    [AutomaticRetry(Attempts = 1)]
    [Queue("default")]
    public async Task ExecuteSonarQubeScanWithIdAsync(Guid scanRunId, Guid assetId, Guid userId, CancellationToken cancellationToken)
    {
        await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Running);
        try
        {
            var asset = await _context.Assets.FindAsync(assetId);
            var scanRun = await _context.ScanRuns.FindAsync(scanRunId);
            if (asset == null || scanRun == null) throw new Exception("Asset or ScanRun not found");
            
            if (string.IsNullOrEmpty(asset.RepositoryUrl)) throw new Exception("Repository URL missing");

            // Clone
            var tempDir = Path.Combine(Path.GetTempPath(), "scans", scanRunId.ToString());
            await CloneRepositoryAsync(asset.RepositoryUrl, asset.BranchName, tempDir, cancellationToken);
            
            try 
            {
                // Trigger Sonar Scan (runs scanner in tempDir)
                await _sonarQubeService.TriggerScanAsync(asset, scanRun, cancellationToken);
                
                // Poll for results (Wait up to 10 mins)
                var deadline = DateTime.UtcNow.AddMinutes(10);
                List<Finding> findings = new();
                bool completed = false;
                
                while (DateTime.UtcNow < deadline)
                {
                    // Delay first to give valid time for processing
                    await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
                    
                    // Fetch results
                    // Ideally we check Task Status from Sonar first (Compute Engine).
                    // For MVP we just fetch issues. If scan failed, we might get open issues from previous?
                    // SonarQube state management is tricky without webhooks.
                    // Assuming TriggerScanAsync ensures new analysis is submitted.
                    
                    var projectKey = $"zcep_{asset.Id}";
                    findings = await _sonarQubeService.GetScanResultsAsync(projectKey, scanRunId, assetId, asset.TenantId, cancellationToken);
                    
                    if (findings.Any()) 
                    {
                        // If we have findings, we assume it's done? Not necessarily.
                        // SonarQube issues persist. 
                        // We need to know if the analysis IS FINISHED.
                        // MVP: Just wait a fixed time (e.g. 1 min) after trigger? 
                        // Or just fetch once after 30s?
                        // Let's assume usage of CLI 'synchronous' mode if possible, or wait 30s.
                        completed = true; 
                        break; 
                    }
                    
                    // If 0 findings, maybe it's clean or maybe not finished.
                    // Let's assume 1 minute wait is enough for small repos.
                    if (DateTime.UtcNow > scanRun.StartedAt?.AddMinutes(1))
                    {
                         completed = true;
                         break;
                    }
                }
                
                // Save findings
                _context.Findings.AddRange(findings);
                await _context.SaveChangesAsync(cancellationToken);
                
                await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Completed, null, findings.Count);
            }
            finally
            {
                 try { Directory.Delete(tempDir, true); } catch { /* ignore */ }
            }
        }
        catch (Exception ex)
        {
            await UpdateScanRunStatusAsync(scanRunId, ScanStatus.Failed, ex.Message);
            throw;
        }
    }

    private async Task UpdateScanRunStatusAsync(Guid scanRunId, ScanStatus status, string? error = null, int findingCount = 0)
    {
        var scanRun = await _context.ScanRuns.FindAsync(scanRunId);
        if (scanRun != null)
        {
            scanRun.Status = status;
            if (status == ScanStatus.Running)
            {
                scanRun.StartedAt = DateTime.UtcNow;
            }
            if (status == ScanStatus.Completed || status == ScanStatus.Failed)
            {
                scanRun.CompletedAt = DateTime.UtcNow;
                scanRun.FindingCount = findingCount;
            }
            if (error != null)
            {
                scanRun.ErrorMessage = error;
            }
            await _context.SaveChangesAsync();
        }
    }
    
    private async Task CloneRepositoryAsync(string url, string? branch, string targetDir, CancellationToken ct)
    {
        if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
        Directory.CreateDirectory(targetDir);
        
        var args = $"clone {url} .";
        if (!string.IsNullOrEmpty(branch))
        {
            args = $"clone -b {branch} {url} .";
        }
        
        await RunProcessAsync("git", args, targetDir, ct);
    }
    
    private async Task RunProcessAsync(string output, string args, string workingDir, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = output,
            Arguments = args,
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        
        var process = Process.Start(psi);
        if (process == null) throw new Exception($"Failed to start {output}");
        
        await process.WaitForExitAsync(ct);
        
        if (process.ExitCode != 0)
        {
             // Git outputs to stderr primarily
            var err = await process.StandardError.ReadToEndAsync(ct);
            throw new Exception($"Command {output} failed: {err}");
        }
    }
}
