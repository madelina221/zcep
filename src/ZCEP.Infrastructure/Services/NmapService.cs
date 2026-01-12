using System.Diagnostics;
using System.Net;
using System.Text;
using System.Xml.Linq;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Interface for Nmap scanning operations
/// </summary>
public interface INmapService
{
    Task<NmapScanResult> ScanAsync(string target, NmapScanOptions options, CancellationToken cancellationToken = default);
    Task<ScanRun> ExecuteScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken = default);
    NmapScanResult ParseXmlOutput(string xmlContent);
}

/// <summary>
/// Nmap scan options
/// </summary>
public record NmapScanOptions
{
    public bool TopPorts { get; init; } = true;
    public int TopPortCount { get; init; } = 1000;
    public bool ServiceVersion { get; init; } = true;
    public bool QuickScan { get; init; } = false;
    public int? Timeout { get; init; } = 300; // seconds
}

/// <summary>
/// Nmap scan result
/// </summary>
public record NmapScanResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public DateTime ScanStartTime { get; init; }
    public DateTime ScanEndTime { get; init; }
    public List<NmapHost> Hosts { get; init; } = new();
}

public record NmapHost
{
    public string IpAddress { get; init; } = string.Empty;
    public string? Hostname { get; init; }
    public string State { get; init; } = string.Empty;
    public List<NmapPort> Ports { get; init; } = new();
}

public record NmapPort
{
    public int PortNumber { get; init; }
    public string Protocol { get; init; } = "tcp";
    public string State { get; init; } = string.Empty;
    public string? ServiceName { get; init; }
    public string? ServiceVersion { get; init; }
    public string? Product { get; init; }
}

/// <summary>
/// Nmap scanner service implementation
/// </summary>
public class NmapService : INmapService
{
    private readonly ZCepDbContext _context;
    private readonly IAuditService _auditService;
    private readonly ILogger<NmapService> _logger;
    private readonly string _nmapPath;
    private readonly string _resultsPath;

    public NmapService(
        ZCepDbContext context, 
        IAuditService auditService,
        ILogger<NmapService> logger)
    {
        _context = context;
        _auditService = auditService;
        _logger = logger;
        
        // Default paths - can be configured via appsettings
        _nmapPath = Environment.GetEnvironmentVariable("NMAP_PATH") ?? "nmap";
        _resultsPath = Environment.GetEnvironmentVariable("NMAP_RESULTS_PATH") ?? "/tmp/nmap-results";
        
        // Ensure results directory exists
        if (!Directory.Exists(_resultsPath))
        {
            Directory.CreateDirectory(_resultsPath);
        }
    }

    public async Task<NmapScanResult> ScanAsync(string target, NmapScanOptions options, CancellationToken cancellationToken = default)
    {
        var resultFile = Path.Combine(_resultsPath, $"scan_{Guid.NewGuid()}.xml");
        
        try
        {
            var args = BuildNmapArguments(target, options, resultFile);
            
            _logger.LogInformation("Starting Nmap scan: {Target} with args: {Args}", target, args);

            var startInfo = new ProcessStartInfo
            {
                FileName = _nmapPath,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    outputBuilder.AppendLine(e.Data);
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    errorBuilder.AppendLine(e.Data);
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            // Wait with timeout
            var timeout = options.Timeout ?? 300;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeout));

            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
                _logger.LogWarning("Nmap scan timed out for target: {Target}", target);
                
                return new NmapScanResult
                {
                    Success = false,
                    Error = "Scan timed out",
                    ScanStartTime = DateTime.UtcNow,
                    ScanEndTime = DateTime.UtcNow
                };
            }

            if (process.ExitCode != 0)
            {
                _logger.LogError("Nmap scan failed: {Error}", errorBuilder.ToString());
                
                return new NmapScanResult
                {
                    Success = false,
                    Error = errorBuilder.ToString(),
                    ScanStartTime = DateTime.UtcNow,
                    ScanEndTime = DateTime.UtcNow
                };
            }

            // Parse XML output
            if (File.Exists(resultFile))
            {
                var xmlContent = await File.ReadAllTextAsync(resultFile, cancellationToken);
                var result = ParseXmlOutput(xmlContent);
                
                _logger.LogInformation(
                    "Nmap scan completed for {Target}: {HostCount} host(s), {PortCount} open port(s)",
                    target,
                    result.Hosts.Count,
                    result.Hosts.Sum(h => h.Ports.Count));

                return result;
            }

            return new NmapScanResult
            {
                Success = false,
                Error = "No output file generated",
                ScanStartTime = DateTime.UtcNow,
                ScanEndTime = DateTime.UtcNow
            };
        }
        finally
        {
            // Cleanup
            if (File.Exists(resultFile))
            {
                try { File.Delete(resultFile); }
                catch { /* ignore cleanup errors */ }
            }
        }
    }

    public async Task<ScanRun> ExecuteScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == assetId && a.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {assetId} not found");

        // Determine target
        var target = asset.IpAddress?.ToString() ?? asset.Hostname;

        // Create scan run
        var scanRun = new ScanRun
        {
            ScanName = $"Nmap Port Scan - {asset.Hostname}",
            ScannerType = ScannerType.Nmap,
            TriggerType = ScanTriggerType.Manual,
            TriggeredById = userId != Guid.Empty ? userId : null,
            Status = ScanStatus.Running,
            StartedAt = DateTime.UtcNow,
            TargetCount = 1
        };

        _context.ScanRuns.Add(scanRun);

        // Create scan target
        var scanTarget = new ScanTarget
        {
            ScanRunId = scanRun.Id,
            AssetId = assetId,
            Status = ScanStatus.Running,
            StartedAt = DateTime.UtcNow
        };

        _context.ScanTargets.Add(scanTarget);
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            // Execute scan
            var options = new NmapScanOptions
            {
                TopPorts = true,
                TopPortCount = asset.Environment == EnvironmentType.Prod ? 100 : 1000,
                ServiceVersion = true
            };

            var result = await ScanAsync(target, options, cancellationToken);

            if (!result.Success)
            {
                scanRun.Status = ScanStatus.Failed;
                scanRun.ErrorMessage = result.Error;
                scanTarget.Status = ScanStatus.Failed;
            }
            else
            {
                // Process results and create findings
                var findingCount = await ProcessScanResults(scanRun, asset, result, cancellationToken);
                
                scanRun.Status = ScanStatus.Completed;
                scanRun.FindingCount = findingCount;
                scanTarget.Status = ScanStatus.Completed;
                scanTarget.FindingCount = findingCount;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nmap scan failed for asset {AssetId}", assetId);
            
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
                new { scanRun.Status, scanRun.FindingCount, Asset = asset.Hostname },
                userId != Guid.Empty ? userId : null,
                null, null, null,
                cancellationToken);
        }

        return scanRun;
    }

    private async Task<int> ProcessScanResults(ScanRun scanRun, Asset asset, NmapScanResult result, CancellationToken cancellationToken)
    {
        var findingCount = 0;

        foreach (var host in result.Hosts)
        {
            foreach (var port in host.Ports.Where(p => p.State.Equals("open", StringComparison.OrdinalIgnoreCase)))
            {
                // Generate finding hash for deduplication
                var findingHash = GenerateFindingHash(asset.Id, port);

                // Check if finding already exists
                var existingFinding = await _context.Findings
                    .FirstOrDefaultAsync(f => f.FindingHash == findingHash && f.IsActive, cancellationToken);

                if (existingFinding != null)
                {
                    // Update existing finding
                    existingFinding.LastSeenAt = DateTime.UtcNow;
                    existingFinding.OccurrenceCount++;
                }
                else
                {
                    // Create new finding
                    var finding = new Finding
                    {
                        FindingHash = findingHash,
                        ScanRunId = scanRun.Id,
                        AssetId = asset.Id,
                        ScannerType = ScannerType.Nmap,
                        Title = $"Open Port: {port.PortNumber}/{port.Protocol}",
                        Description = BuildPortDescription(port),
                        Severity = DeterminePortSeverity(port),
                        Status = FindingStatus.New,
                        Endpoint = $"{host.IpAddress}:{port.PortNumber}",
                        RemediationHint = GetPortRemediationHint(port)
                    };

                    // Calculate risk score
                    finding.RiskScore = CalculateRiskScore(finding, asset);

                    _context.Findings.Add(finding);
                    findingCount++;
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return findingCount;
    }

    public NmapScanResult ParseXmlOutput(string xmlContent)
    {
        try
        {
            var doc = XDocument.Parse(xmlContent);
            var nmapRun = doc.Root;

            var result = new NmapScanResult
            {
                Success = true,
                ScanStartTime = ParseUnixTimestamp(nmapRun?.Attribute("start")?.Value),
                ScanEndTime = DateTime.UtcNow,
                Hosts = new List<NmapHost>()
            };

            var hosts = nmapRun?.Elements("host") ?? Enumerable.Empty<XElement>();

            foreach (var host in hosts)
            {
                var status = host.Element("status")?.Attribute("state")?.Value ?? "unknown";
                
                if (status != "up") continue;

                var nmapHost = new NmapHost
                {
                    State = status,
                    IpAddress = host.Element("address")?.Attribute("addr")?.Value ?? "",
                    Hostname = host.Element("hostnames")?.Element("hostname")?.Attribute("name")?.Value,
                    Ports = new List<NmapPort>()
                };

                var ports = host.Element("ports")?.Elements("port") ?? Enumerable.Empty<XElement>();

                foreach (var port in ports)
                {
                    var portState = port.Element("state")?.Attribute("state")?.Value;
                    var service = port.Element("service");

                    nmapHost.Ports.Add(new NmapPort
                    {
                        PortNumber = int.Parse(port.Attribute("portid")?.Value ?? "0"),
                        Protocol = port.Attribute("protocol")?.Value ?? "tcp",
                        State = portState ?? "unknown",
                        ServiceName = service?.Attribute("name")?.Value,
                        Product = service?.Attribute("product")?.Value,
                        ServiceVersion = service?.Attribute("version")?.Value
                    });
                }

                result.Hosts.Add(nmapHost);
            }

            return result;
        }
        catch (Exception ex)
        {
            return new NmapScanResult
            {
                Success = false,
                Error = $"Failed to parse XML: {ex.Message}",
                ScanStartTime = DateTime.UtcNow,
                ScanEndTime = DateTime.UtcNow
            };
        }
    }

    private static string BuildNmapArguments(string target, NmapScanOptions options, string outputFile)
    {
        var args = new List<string>();

        // Output format
        args.Add($"-oX \"{outputFile}\"");

        // Scan type
        args.Add("-sS"); // SYN scan

        // Service version detection
        if (options.ServiceVersion)
            args.Add("-sV");

        // Port selection
        if (options.TopPorts)
            args.Add($"--top-ports {options.TopPortCount}");

        // Timing
        args.Add(options.QuickScan ? "-T4" : "-T3");

        // Target
        args.Add(target);

        return string.Join(" ", args);
    }

    private static DateTime ParseUnixTimestamp(string? timestamp)
    {
        if (long.TryParse(timestamp, out var unix))
        {
            return DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;
        }
        return DateTime.UtcNow;
    }

    private static string GenerateFindingHash(Guid assetId, NmapPort port)
    {
        var data = $"{assetId}|{port.PortNumber}|{port.Protocol}|open_port";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string BuildPortDescription(NmapPort port)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Open port detected: {port.PortNumber}/{port.Protocol}");
        
        if (!string.IsNullOrEmpty(port.ServiceName))
            sb.AppendLine($"Service: {port.ServiceName}");
        
        if (!string.IsNullOrEmpty(port.Product))
            sb.AppendLine($"Product: {port.Product}");
        
        if (!string.IsNullOrEmpty(port.ServiceVersion))
            sb.AppendLine($"Version: {port.ServiceVersion}");

        return sb.ToString();
    }

    private static FindingSeverity DeterminePortSeverity(NmapPort port)
    {
        // High-risk ports
        var criticalPorts = new[] { 21, 23, 445, 3389, 5900 }; // FTP, Telnet, SMB, RDP, VNC
        var highPorts = new[] { 22, 25, 110, 143, 1433, 3306, 5432, 27017 }; // SSH, SMTP, POP3, IMAP, SQL servers
        
        if (criticalPorts.Contains(port.PortNumber))
            return FindingSeverity.High;
        
        if (highPorts.Contains(port.PortNumber))
            return FindingSeverity.Medium;

        return FindingSeverity.Low;
    }

    private static string GetPortRemediationHint(NmapPort port)
    {
        return port.PortNumber switch
        {
            21 => "FTP is insecure. Consider using SFTP or disabling if not needed.",
            22 => "Ensure SSH is properly configured with key-based authentication.",
            23 => "Telnet transmits data in cleartext. Replace with SSH immediately.",
            25 => "SMTP should be properly secured with TLS.",
            80 => "HTTP should be redirected to HTTPS.",
            110 => "POP3 should use TLS encryption.",
            143 => "IMAP should use TLS encryption.",
            443 => "Ensure TLS configuration is up to date.",
            445 => "SMB should be firewalled from external access.",
            1433 => "SQL Server should not be exposed to the internet.",
            3306 => "MySQL should not be exposed to the internet.",
            3389 => "RDP should be protected by VPN or firewall rules.",
            5432 => "PostgreSQL should not be exposed to the internet.",
            5900 => "VNC should not be exposed to the internet.",
            27017 => "MongoDB should not be exposed to the internet.",
            _ => "Review if this port needs to be open. Close unnecessary ports."
        };
    }

    private static decimal CalculateRiskScore(Finding finding, Asset asset)
    {
        // Base score from severity
        var baseScore = finding.Severity switch
        {
            FindingSeverity.Critical => 9.0m,
            FindingSeverity.High => 7.0m,
            FindingSeverity.Medium => 5.0m,
            FindingSeverity.Low => 3.0m,
            _ => 1.0m
        };

        // Criticality multiplier
        var criticalityFactor = asset.Criticality switch
        {
            CriticalityLevel.Critical => 2.0m,
            CriticalityLevel.High => 1.5m,
            CriticalityLevel.Medium => 1.0m,
            CriticalityLevel.Low => 0.7m,
            _ => 1.0m
        };

        // Exposure factor
        var exposureFactor = asset.InternetExposed ? 1.5m : 1.0m;

        // Calculate and normalize
        var rawScore = baseScore * criticalityFactor * exposureFactor;
        return Math.Min(rawScore / 3.0m * 10.0m, 10.0m);
    }
}
