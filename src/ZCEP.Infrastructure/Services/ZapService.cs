using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// ZAP service configuration
/// </summary>
public class ZapConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 8080;
    public string ApiKey { get; set; } = "";
    public int SpiderTimeoutMinutes { get; set; } = 10;
    public int ActiveScanTimeoutMinutes { get; set; } = 60;
    public int PollIntervalSeconds { get; set; } = 5;
    public int DefaultRateLimit { get; set; } = 20; // req/sec
    public int ProductionRateLimit { get; set; } = 10; // req/sec
}

/// <summary>
/// Interface for ZAP scanning operations
/// </summary>
public interface IZapService
{
    Task<ZapScanResult> ScanAsync(string targetUrl, ZapScanOptions options, CancellationToken cancellationToken = default);
    Task<ScanRun> ExecuteScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken = default);
    Task<ZapStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

public record ZapScanOptions
{
    public bool IncludeSpider { get; init; } = true;
    public bool IncludeAjaxSpider { get; init; } = false;
    public bool IncludeActiveScan { get; init; } = true;
    public int? RateLimit { get; init; }
    public bool UseAuthentication { get; init; } = false;
    public Guid? AuthConfigId { get; init; }
    public string? ScanPolicy { get; init; }
}

public record ZapScanResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public int UrlsScanned { get; init; }
    public List<ZapAlert> Alerts { get; init; } = new();
}

public record ZapAlert
{
    public string PluginId { get; init; } = string.Empty;
    public string AlertRef { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Risk { get; init; } = string.Empty;
    public int Confidence { get; init; }
    public string? Description { get; init; }
    public string Url { get; init; } = string.Empty;
    public string? Method { get; init; }
    public string? Param { get; init; }
    public string? Attack { get; init; }
    public string? Evidence { get; init; }
    public string? Solution { get; init; }
    public string? Reference { get; init; }
    public List<string> CweIds { get; init; } = new();
    public List<string> WascIds { get; init; } = new();
}

public record ZapStatus
{
    public bool IsConnected { get; init; }
    public string? Version { get; init; }
    public int ActiveScans { get; init; }
    public string? Error { get; init; }
}

/// <summary>
/// OWASP ZAP scanner service implementation
/// </summary>
public class ZapService : IZapService
{
    private readonly ZCepDbContext _context;
    private readonly IAuditService _auditService;
    private readonly ILogger<ZapService> _logger;
    private readonly ZapConfig _config;
    private readonly HttpClient _httpClient;

    public ZapService(
        ZCepDbContext context,
        IAuditService auditService,
        ILogger<ZapService> logger,
        IOptions<ZapConfig> config,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _auditService = auditService;
        _logger = logger;
        _config = config.Value;
        _httpClient = httpClientFactory.CreateClient("ZAP");

        _httpClient.BaseAddress = new Uri($"http://{_config.Host}:{_config.Port}");
        _httpClient.Timeout = TimeSpan.FromMinutes(5);
    }

    public async Task<ZapStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await CallZapApiAsync("core/view/version", cancellationToken);
            var version = response.GetProperty("version").GetString();

            // Get number of active scans
            var scansResponse = await CallZapApiAsync("ascan/view/scans", cancellationToken);
            var activeScans = scansResponse.GetProperty("scans").EnumerateArray()
                .Count(s => s.GetProperty("state").GetString() == "RUNNING");

            return new ZapStatus
            {
                IsConnected = true,
                Version = version,
                ActiveScans = activeScans
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to ZAP");
            return new ZapStatus
            {
                IsConnected = false,
                Error = ex.Message
            };
        }
    }

    public async Task<ZapScanResult> ScanAsync(string targetUrl, ZapScanOptions options, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        var urlsScanned = 0;

        try
        {
            _logger.LogInformation("Starting ZAP scan for target: {Target}", targetUrl);

            // Configure rate limit
            var rateLimit = options.RateLimit ?? _config.DefaultRateLimit;
            await SetRateLimitAsync(rateLimit, cancellationToken);

            // 1. Access the target
            await AccessTargetAsync(targetUrl, cancellationToken);

            // 2. Spider
            if (options.IncludeSpider)
            {
                await RunSpiderAsync(targetUrl, cancellationToken);
            }

            // 3. Ajax Spider (optional)
            if (options.IncludeAjaxSpider)
            {
                await RunAjaxSpiderAsync(targetUrl, cancellationToken);
            }

            // 4. Active Scan
            if (options.IncludeActiveScan)
            {
                await RunActiveScanAsync(targetUrl, options.ScanPolicy, cancellationToken);
            }

            // 5. Get results
            var alerts = await GetAlertsAsync(targetUrl, cancellationToken);
            urlsScanned = await GetScannedUrlCountAsync(targetUrl, cancellationToken);

            _logger.LogInformation(
                "ZAP scan completed for {Target}: {AlertCount} alerts, {UrlCount} URLs",
                targetUrl, alerts.Count, urlsScanned);

            return new ZapScanResult
            {
                Success = true,
                StartTime = startTime,
                EndTime = DateTime.UtcNow,
                UrlsScanned = urlsScanned,
                Alerts = alerts
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ZAP scan failed for target: {Target}", targetUrl);

            return new ZapScanResult
            {
                Success = false,
                Error = ex.Message,
                StartTime = startTime,
                EndTime = DateTime.UtcNow,
                UrlsScanned = urlsScanned
            };
        }
    }

    public async Task<ScanRun> ExecuteScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets
            .Include(a => a.ScanProfile)
            .FirstOrDefaultAsync(a => a.Id == assetId && a.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {assetId} not found");

        // Build target URL
        var targetUrl = BuildTargetUrl(asset);

        // Create scan run
        var scanRun = new ScanRun
        {
            ScanName = $"ZAP Web Scan - {asset.Hostname}",
            ScannerType = ScannerType.Zap,
            TriggerType = ScanTriggerType.Manual,
            TriggeredById = userId != Guid.Empty ? userId : null,
            ScanProfileId = asset.ScanProfileId,
            Status = ScanStatus.Running,
            StartedAt = DateTime.UtcNow,
            TargetCount = 1
        };

        _context.ScanRuns.Add(scanRun);

        var scanTarget = new ScanTarget
        {
            ScanRunId = scanRun.Id,
            AssetId = assetId,
            TargetUrl = targetUrl,
            Status = ScanStatus.Running,
            StartedAt = DateTime.UtcNow
        };

        _context.ScanTargets.Add(scanTarget);
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            var options = new ZapScanOptions
            {
                IncludeSpider = true,
                IncludeAjaxSpider = false,
                IncludeActiveScan = true,
                RateLimit = asset.Environment == EnvironmentType.Prod
                    ? _config.ProductionRateLimit
                    : _config.DefaultRateLimit,
                UseAuthentication = asset.AuthRequired
            };

            var result = await ScanAsync(targetUrl, options, cancellationToken);

            if (!result.Success)
            {
                scanRun.Status = ScanStatus.Failed;
                scanRun.ErrorMessage = result.Error;
                scanTarget.Status = ScanStatus.Failed;
            }
            else
            {
                var findingCount = await ProcessAlertsAsync(
                    scanRun, asset, result.Alerts, cancellationToken);

                scanRun.Status = ScanStatus.Completed;
                scanRun.FindingCount = findingCount;
                scanTarget.Status = ScanStatus.Completed;
                scanTarget.FindingCount = findingCount;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ZAP scan failed for asset {AssetId}", assetId);

            scanRun.Status = ScanStatus.Failed;
            scanRun.ErrorMessage = ex.Message;
            scanTarget.Status = ScanStatus.Failed;
        }
        finally
        {
            scanRun.CompletedAt = DateTime.UtcNow;
            scanTarget.CompletedAt = DateTime.UtcNow;
            asset.LastScanDate = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            await _auditService.LogAsync(
                "scan.completed",
                "ScanRun",
                scanRun.Id,
                null,
                new { scanRun.Status, scanRun.FindingCount, Asset = asset.Hostname, Scanner = "ZAP" },
                userId != Guid.Empty ? userId : null,
                null, null, null,
                cancellationToken);
        }

        return scanRun;
    }

    // ZAP API helpers

    private async Task<JsonElement> CallZapApiAsync(string endpoint, CancellationToken cancellationToken)
    {
        var url = $"/JSON/{endpoint}";
        if (!string.IsNullOrEmpty(_config.ApiKey))
        {
            url += url.Contains('?') ? $"&apikey={_config.ApiKey}" : $"?apikey={_config.ApiKey}";
        }

        var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonDocument.Parse(content).RootElement;
    }

    private async Task SetRateLimitAsync(int requestsPerSecond, CancellationToken cancellationToken)
    {
        var delayMs = 1000 / requestsPerSecond;
        // Use the correct ZAP API for setting delay between requests
        await CallZapApiAsync($"ascan/action/setOptionDelayInMs/?Integer={delayMs}", cancellationToken);
    }

    private async Task AccessTargetAsync(string targetUrl, CancellationToken cancellationToken)
    {
        await CallZapApiAsync($"core/action/accessUrl/?url={Uri.EscapeDataString(targetUrl)}", cancellationToken);
    }

    private async Task RunSpiderAsync(string targetUrl, CancellationToken cancellationToken)
    {
        // Start spider
        var response = await CallZapApiAsync(
            $"spider/action/scan/?url={Uri.EscapeDataString(targetUrl)}",
            cancellationToken);

        var scanId = response.GetProperty("scan").GetString();
        if (string.IsNullOrEmpty(scanId)) return;

        // Wait for completion
        var timeout = TimeSpan.FromMinutes(_config.SpiderTimeoutMinutes);
        var deadline = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var status = await CallZapApiAsync($"spider/view/status/?scanId={scanId}", cancellationToken);
            var progressStr = status.GetProperty("status").GetString();
            var progress = int.TryParse(progressStr, out var p) ? p : 0;

            if (progress >= 100) break;

            await Task.Delay(TimeSpan.FromSeconds(_config.PollIntervalSeconds), cancellationToken);
        }

        _logger.LogDebug("Spider completed for {Target}", targetUrl);
    }

    private async Task RunAjaxSpiderAsync(string targetUrl, CancellationToken cancellationToken)
    {
        await CallZapApiAsync(
            $"ajaxSpider/action/scan/?url={Uri.EscapeDataString(targetUrl)}",
            cancellationToken);

        // Wait for completion
        var timeout = TimeSpan.FromMinutes(_config.SpiderTimeoutMinutes);
        var deadline = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var status = await CallZapApiAsync("ajaxSpider/view/status", cancellationToken);
            var state = status.GetProperty("status").GetString();

            if (state == "stopped") break;

            await Task.Delay(TimeSpan.FromSeconds(_config.PollIntervalSeconds), cancellationToken);
        }
    }

    private async Task RunActiveScanAsync(string targetUrl, string? policy, CancellationToken cancellationToken)
    {
        var url = $"ascan/action/scan/?url={Uri.EscapeDataString(targetUrl)}";
        if (!string.IsNullOrEmpty(policy))
        {
            url += $"&scanPolicyName={Uri.EscapeDataString(policy)}";
        }

        var response = await CallZapApiAsync(url, cancellationToken);
        var scanId = response.GetProperty("scan").GetString();
        if (string.IsNullOrEmpty(scanId)) return;

        // Wait for completion
        var timeout = TimeSpan.FromMinutes(_config.ActiveScanTimeoutMinutes);
        var deadline = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var status = await CallZapApiAsync($"ascan/view/status/?scanId={scanId}", cancellationToken);
            var progressStr = status.GetProperty("status").GetString();
            var progress = int.TryParse(progressStr, out var p) ? p : 0;

            _logger.LogDebug("Active scan progress: {Progress}%", progress);

            if (progress >= 100) break;

            await Task.Delay(TimeSpan.FromSeconds(_config.PollIntervalSeconds), cancellationToken);
        }

        _logger.LogDebug("Active scan completed for {Target}", targetUrl);
    }

    private async Task<List<ZapAlert>> GetAlertsAsync(string targetUrl, CancellationToken cancellationToken)
    {
        var alerts = new List<ZapAlert>();

        var response = await CallZapApiAsync(
            $"core/view/alerts/?baseurl={Uri.EscapeDataString(targetUrl)}&start=0&count=1000",
            cancellationToken);

        foreach (var alert in response.GetProperty("alerts").EnumerateArray())
        {
            alerts.Add(new ZapAlert
            {
                PluginId = alert.GetProperty("pluginId").GetString() ?? "",
                AlertRef = alert.GetProperty("alertRef").GetString() ?? "",
                Name = alert.GetProperty("name").GetString() ?? "",
                Risk = alert.GetProperty("risk").GetString() ?? "",
                Confidence = int.TryParse(alert.GetProperty("confidence").GetString(), out var c) ? c : 0,
                Description = alert.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                Url = alert.GetProperty("url").GetString() ?? "",
                Method = alert.TryGetProperty("method", out var method) ? method.GetString() : null,
                Param = alert.TryGetProperty("param", out var param) ? param.GetString() : null,
                Attack = alert.TryGetProperty("attack", out var attack) ? attack.GetString() : null,
                Evidence = alert.TryGetProperty("evidence", out var evidence) ? evidence.GetString() : null,
                Solution = alert.TryGetProperty("solution", out var solution) ? solution.GetString() : null,
                Reference = alert.TryGetProperty("reference", out var reference) ? reference.GetString() : null,
                CweIds = ExtractCweIds(alert),
                WascIds = ExtractWascIds(alert)
            });
        }

        return alerts;
    }

    private async Task<int> GetScannedUrlCountAsync(string targetUrl, CancellationToken cancellationToken)
    {
        try
        {
            var response = await CallZapApiAsync(
                $"core/view/numberOfMessages/?baseurl={Uri.EscapeDataString(targetUrl)}",
                cancellationToken);
            return response.GetProperty("numberOfMessages").GetInt32();
        }
        catch
        {
            return 0;
        }
    }

    private async Task<int> ProcessAlertsAsync(
        ScanRun scanRun,
        Asset asset,
        List<ZapAlert> alerts,
        CancellationToken cancellationToken)
    {
        var findingCount = 0;

        foreach (var alert in alerts)
        {
            // Skip informational
            if (alert.Risk.Equals("Informational", StringComparison.OrdinalIgnoreCase))
                continue;

            var findingHash = GenerateFindingHash(asset.Id, alert);

            var existingFinding = await _context.Findings
                .FirstOrDefaultAsync(f => f.FindingHash == findingHash && f.IsActive, cancellationToken);

            if (existingFinding != null)
            {
                existingFinding.LastSeenAt = DateTime.UtcNow;
                existingFinding.OccurrenceCount++;
            }
            else
            {
                var finding = new Finding
                {
                    FindingHash = findingHash,
                    ScanRunId = scanRun.Id,
                    AssetId = asset.Id,
                    ScannerType = ScannerType.Zap,
                    VulnerabilityId = alert.CweIds.FirstOrDefault() ?? alert.PluginId,
                    Title = alert.Name,
                    Description = alert.Description,
                    Endpoint = alert.Url,
                    Method = alert.Method,
                    Parameter = alert.Param,
                    Severity = ParseZapRisk(alert.Risk),
                    Status = FindingStatus.New,
                    RemediationHint = alert.Solution
                };

                finding.RiskScore = CalculateRiskScore(finding, asset);

                _context.Findings.Add(finding);
                findingCount++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return findingCount;
    }

    private static string BuildTargetUrl(Asset asset)
    {
        var scheme = asset.AssetType == AssetType.Web ? "https" : "http";
        return $"{scheme}://{asset.Hostname}";
    }

    private static List<string> ExtractCweIds(JsonElement alert)
    {
        var cweIds = new List<string>();
        if (alert.TryGetProperty("cweid", out var cwe))
        {
            var id = cwe.GetString();
            if (!string.IsNullOrEmpty(id) && id != "0" && id != "-1")
            {
                cweIds.Add($"CWE-{id}");
            }
        }
        return cweIds;
    }

    private static List<string> ExtractWascIds(JsonElement alert)
    {
        var wascIds = new List<string>();
        if (alert.TryGetProperty("wascid", out var wasc))
        {
            var id = wasc.GetString();
            if (!string.IsNullOrEmpty(id) && id != "0" && id != "-1")
            {
                wascIds.Add($"WASC-{id}");
            }
        }
        return wascIds;
    }

    private static string GenerateFindingHash(Guid assetId, ZapAlert alert)
    {
        var data = $"{assetId}|{alert.PluginId}|{alert.Url}|{alert.Param}|zap";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static FindingSeverity ParseZapRisk(string risk)
    {
        return risk.ToLower() switch
        {
            "high" => FindingSeverity.High,
            "medium" => FindingSeverity.Medium,
            "low" => FindingSeverity.Low,
            _ => FindingSeverity.Info
        };
    }

    private static decimal CalculateRiskScore(Finding finding, Asset asset)
    {
        var baseScore = finding.Severity switch
        {
            FindingSeverity.Critical => 9.0m,
            FindingSeverity.High => 7.0m,
            FindingSeverity.Medium => 5.0m,
            FindingSeverity.Low => 3.0m,
            _ => 1.0m
        };

        var criticalityFactor = asset.Criticality switch
        {
            CriticalityLevel.Critical => 1.4m,
            CriticalityLevel.High => 1.2m,
            CriticalityLevel.Medium => 1.0m,
            CriticalityLevel.Low => 0.8m,
            _ => 1.0m
        };

        var exposureFactor = asset.InternetExposed ? 1.3m : 1.0m;
        var authFactor = asset.AuthRequired ? 0.9m : 1.0m; // Slightly lower if requires auth

        var rawScore = baseScore * criticalityFactor * exposureFactor * authFactor;
        return Math.Min(Math.Round(rawScore, 1), 10.0m);
    }
}
