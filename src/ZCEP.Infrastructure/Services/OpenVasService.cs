using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// OpenVAS/GVM service configuration
/// </summary>
public class OpenVasConfig
{
    public string GvmHost { get; set; } = "localhost";
    public int GvmPort { get; set; } = 9390;
    public string Username { get; set; } = "admin";
    public string Password { get; set; } = "admin";
    public string ScanConfigId { get; set; } = "daba56c8-73ec-11df-a475-002264764cea"; // Full and fast
    public int PollIntervalSeconds { get; set; } = 30;
    public int TimeoutMinutes { get; set; } = 120;
}

/// <summary>
/// Interface for OpenVAS scanning operations
/// </summary>
public interface IOpenVasService
{
    Task<OpenVasScanResult> ScanAsync(string target, OpenVasScanOptions options, CancellationToken cancellationToken = default);
    Task<ScanRun> ExecuteScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken = default);
    Task<OpenVasStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

public record OpenVasScanOptions
{
    public string? ScanConfigId { get; init; }
    public int? TimeoutMinutes { get; init; }
    public bool DeepScan { get; init; } = false;
}

public record OpenVasScanResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? TaskId { get; init; }
    public string? ReportId { get; init; }
    public DateTime StartTime { get; init; }
    public DateTime EndTime { get; init; }
    public List<OpenVasVulnerability> Vulnerabilities { get; init; } = new();
}

public record OpenVasVulnerability
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; }
    public string Protocol { get; init; } = "tcp";
    public string Severity { get; init; } = string.Empty;
    public decimal? CvssScore { get; init; }
    public string? CvssVector { get; init; }
    public List<string> Cves { get; init; } = new();
    public string? Solution { get; init; }
    public string? Impact { get; init; }
    public string? Detection { get; init; }
}

public record OpenVasStatus
{
    public bool IsConnected { get; init; }
    public string? Version { get; init; }
    public int ActiveTasks { get; init; }
    public string? Error { get; init; }
}

/// <summary>
/// OpenVAS/GVM scanner service implementation using GMP protocol over TCP/TLS
/// </summary>
public class OpenVasService : IOpenVasService
{
    private readonly ZCepDbContext _context;
    private readonly IAuditService _auditService;
    private readonly ILogger<OpenVasService> _logger;
    private readonly OpenVasConfig _config;

    public OpenVasService(
        ZCepDbContext context,
        IAuditService auditService,
        ILogger<OpenVasService> logger,
        IOptions<OpenVasConfig> config)
    {
        _context = context;
        _auditService = auditService;
        _logger = logger;
        _config = config.Value;
    }

    public async Task<OpenVasStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await SendGmpCommandAsync("<get_version/>", cancellationToken);
            
            if (response.Contains("<version>"))
            {
                var doc = XDocument.Parse(response);
                var version = doc.Descendants("version").FirstOrDefault()?.Value;
                
                // Get active tasks count
                var tasksResponse = await SendGmpCommandAsync(
                    "<get_tasks filter=\"status=Running\"/>", cancellationToken);
                var tasksDoc = XDocument.Parse(tasksResponse);
                var activeTasks = tasksDoc.Descendants("task").Count();

                return new OpenVasStatus
                {
                    IsConnected = true,
                    Version = version,
                    ActiveTasks = activeTasks
                };
            }

            return new OpenVasStatus
            {
                IsConnected = false,
                Error = "Invalid response from GVM"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to OpenVAS");
            return new OpenVasStatus
            {
                IsConnected = false,
                Error = ex.Message
            };
        }
    }

    public async Task<OpenVasScanResult> ScanAsync(string target, OpenVasScanOptions options, CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        string? taskId = null;
        string? targetId = null;

        try
        {
            _logger.LogInformation("Starting OpenVAS scan for target: {Target}", target);

            // 1. Create target
            targetId = await CreateTargetAsync(target, cancellationToken);
            if (string.IsNullOrEmpty(targetId))
            {
                return new OpenVasScanResult
                {
                    Success = false,
                    Error = "Failed to create target",
                    StartTime = startTime,
                    EndTime = DateTime.UtcNow
                };
            }

            // 2. Create task
            var scanConfigId = options.ScanConfigId ?? _config.ScanConfigId;
            taskId = await CreateTaskAsync(target, targetId, scanConfigId, cancellationToken);
            if (string.IsNullOrEmpty(taskId))
            {
                return new OpenVasScanResult
                {
                    Success = false,
                    Error = "Failed to create task",
                    StartTime = startTime,
                    EndTime = DateTime.UtcNow
                };
            }

            // 3. Start task
            var reportId = await StartTaskAsync(taskId, cancellationToken);
            if (string.IsNullOrEmpty(reportId))
            {
                return new OpenVasScanResult
                {
                    Success = false,
                    Error = "Failed to start task",
                    TaskId = taskId,
                    StartTime = startTime,
                    EndTime = DateTime.UtcNow
                };
            }

            // 4. Poll for completion
            var timeout = TimeSpan.FromMinutes(options.TimeoutMinutes ?? _config.TimeoutMinutes);
            var pollInterval = TimeSpan.FromSeconds(_config.PollIntervalSeconds);
            var deadline = DateTime.UtcNow.Add(timeout);

            while (DateTime.UtcNow < deadline)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var status = await GetTaskStatusAsync(taskId, cancellationToken);
                
                _logger.LogDebug("OpenVAS task {TaskId} status: {Status}", taskId, status);

                if (status == "Done")
                {
                    // 5. Get results
                    var vulnerabilities = await GetReportResultsAsync(reportId, cancellationToken);

                    _logger.LogInformation(
                        "OpenVAS scan completed for {Target}: {Count} vulnerabilities found",
                        target, vulnerabilities.Count);

                    return new OpenVasScanResult
                    {
                        Success = true,
                        TaskId = taskId,
                        ReportId = reportId,
                        StartTime = startTime,
                        EndTime = DateTime.UtcNow,
                        Vulnerabilities = vulnerabilities
                    };
                }

                if (status == "Stopped" || status == "Stop Requested")
                {
                    return new OpenVasScanResult
                    {
                        Success = false,
                        Error = "Scan was stopped",
                        TaskId = taskId,
                        ReportId = reportId,
                        StartTime = startTime,
                        EndTime = DateTime.UtcNow
                    };
                }

                await Task.Delay(pollInterval, cancellationToken);
            }

            // Timeout - stop the task
            await StopTaskAsync(taskId, cancellationToken);

            return new OpenVasScanResult
            {
                Success = false,
                Error = "Scan timed out",
                TaskId = taskId,
                ReportId = reportId,
                StartTime = startTime,
                EndTime = DateTime.UtcNow
            };
        }
        catch (OperationCanceledException)
        {
            if (!string.IsNullOrEmpty(taskId))
            {
                await StopTaskAsync(taskId, CancellationToken.None);
            }
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenVAS scan failed for target: {Target}", target);
            
            return new OpenVasScanResult
            {
                Success = false,
                Error = ex.Message,
                TaskId = taskId,
                StartTime = startTime,
                EndTime = DateTime.UtcNow
            };
        }
        finally
        {
            // Cleanup: delete task and target
            if (!string.IsNullOrEmpty(taskId))
            {
                await DeleteTaskAsync(taskId, CancellationToken.None);
            }
            if (!string.IsNullOrEmpty(targetId))
            {
                await DeleteTargetAsync(targetId, CancellationToken.None);
            }
        }
    }

    public async Task<ScanRun> ExecuteScanAsync(Guid assetId, Guid userId, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets
            .FirstOrDefaultAsync(a => a.Id == assetId && a.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {assetId} not found");

        var target = asset.IpAddress?.ToString() ?? asset.Hostname;

        // Create scan run
        var scanRun = new ScanRun
        {
            ScanName = $"OpenVAS Vulnerability Scan - {asset.Hostname}",
            ScannerType = ScannerType.OpenVas,
            TriggerType = ScanTriggerType.Manual,
            TriggeredById = userId != Guid.Empty ? userId : null,
            Status = ScanStatus.Running,
            StartedAt = DateTime.UtcNow,
            TargetCount = 1
        };

        _context.ScanRuns.Add(scanRun);

        var scanTarget = new ScanTarget
        {
            ScanRunId = scanRun.Id,
            AssetId = assetId,
            Status = ScanStatus.Running,
            StartedAt = DateTime.UtcNow
        };

        _context.ScanTargets.Add(scanTarget);
        await _context.SaveChangesAsync(cancellationToken);

        // Detach entities to avoid tracking issues during long-running scan
        _context.Entry(scanRun).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
        _context.Entry(scanTarget).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
        _context.Entry(asset).State = Microsoft.EntityFrameworkCore.EntityState.Detached;

        try
        {
            var options = new OpenVasScanOptions
            {
                DeepScan = asset.Criticality == CriticalityLevel.Critical
            };

            var result = await ScanAsync(target, options, cancellationToken);

            // Re-attach entities for update
            _context.Attach(scanRun);
            _context.Attach(scanTarget);
            _context.Attach(asset);

            if (!result.Success)
            {
                scanRun.Status = ScanStatus.Failed;
                scanRun.ErrorMessage = result.Error;
                scanTarget.Status = ScanStatus.Failed;
            }
            else
            {
                var findingCount = await ProcessVulnerabilitiesAsync(
                    scanRun, asset, result.Vulnerabilities, CancellationToken.None);

                scanRun.Status = ScanStatus.Completed;
                scanRun.FindingCount = findingCount;
                scanTarget.Status = ScanStatus.Completed;
                scanTarget.FindingCount = findingCount;
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("OpenVAS scan was cancelled for asset {AssetId}", assetId);
            
            // Re-fetch and update in a new context scope to avoid tracking issues
            var freshScanRun = await _context.ScanRuns.FindAsync(scanRun.Id);
            var freshScanTarget = await _context.ScanTargets.FindAsync(scanTarget.Id);
            
            if (freshScanRun != null)
            {
                freshScanRun.Status = ScanStatus.Failed;
                freshScanRun.ErrorMessage = "Scan was cancelled";
                freshScanRun.CompletedAt = DateTime.UtcNow;
            }
            if (freshScanTarget != null)
            {
                freshScanTarget.Status = ScanStatus.Failed;
                freshScanTarget.CompletedAt = DateTime.UtcNow;
            }
            
            await _context.SaveChangesAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenVAS scan failed for asset {AssetId}", assetId);
            
            // Re-attach if detached
            if (_context.Entry(scanRun).State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            {
                _context.Attach(scanRun);
                _context.Attach(scanTarget);
            }
            
            scanRun.Status = ScanStatus.Failed;
            scanRun.ErrorMessage = ex.Message;
            scanTarget.Status = ScanStatus.Failed;
        }
        finally
        {
            scanRun.CompletedAt = DateTime.UtcNow;
            scanTarget.CompletedAt = DateTime.UtcNow;
            asset.LastScanDate = DateTime.UtcNow;

            // Use CancellationToken.None to ensure save completes even if request is cancelled
            await _context.SaveChangesAsync(CancellationToken.None);

            await _auditService.LogAsync(
                "scan.completed",
                "ScanRun",
                scanRun.Id,
                null,
                new { scanRun.Status, scanRun.FindingCount, Asset = asset.Hostname, Scanner = "OpenVAS" },
                userId != Guid.Empty ? userId : null,
                null, null, null,
                CancellationToken.None);
        }

        return scanRun;
    }

    private async Task<int> ProcessVulnerabilitiesAsync(
        ScanRun scanRun, 
        Asset asset, 
        List<OpenVasVulnerability> vulnerabilities,
        CancellationToken cancellationToken)
    {
        var findingCount = 0;

        foreach (var vuln in vulnerabilities)
        {
            var findingHash = GenerateFindingHash(asset.Id, vuln);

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
                    ScannerType = ScannerType.OpenVas,
                    VulnerabilityId = vuln.Cves.FirstOrDefault() ?? vuln.Id,
                    Title = vuln.Name,
                    Description = vuln.Description,
                    Endpoint = $"{vuln.Host}:{vuln.Port}/{vuln.Protocol}",
                    Severity = ParseSeverity(vuln.Severity, vuln.CvssScore),
                    CvssScore = vuln.CvssScore,
                    CvssVector = vuln.CvssVector,
                    Status = FindingStatus.New,
                    RemediationHint = vuln.Solution
                };

                finding.RiskScore = CalculateRiskScore(finding, asset);

                _context.Findings.Add(finding);
                findingCount++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        return findingCount;
    }

    // GMP Protocol helpers

    private async Task<string> SendGmpCommandAsync(string command, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(_config.GvmHost, _config.GvmPort, cancellationToken);

        using var sslStream = new SslStream(
            client.GetStream(), 
            false, 
            new RemoteCertificateValidationCallback((sender, certificate, chain, errors) => true),
            null);

        await sslStream.AuthenticateAsClientAsync(_config.GvmHost);

        // Authenticate
        var authCommand = $"<authenticate><credentials><username>{_config.Username}</username><password>{_config.Password}</password></credentials></authenticate>";
        await SendXmlAsync(sslStream, authCommand, cancellationToken);
        var authResponse = await ReadXmlAsync(sslStream, cancellationToken);

        if (!authResponse.Contains("status=\"200\""))
        {
            throw new Exception("OpenVAS authentication failed");
        }

        // Send actual command
        await SendXmlAsync(sslStream, command, cancellationToken);
        var response = await ReadXmlAsync(sslStream, cancellationToken);

        return response;
    }

    private async Task SendXmlAsync(SslStream stream, string xml, CancellationToken cancellationToken)
    {
        var data = Encoding.UTF8.GetBytes(xml);
        await stream.WriteAsync(data, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private async Task<string> ReadXmlAsync(SslStream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        var sb = new StringBuilder();
        
        // Read initial data
        int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
        sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));

        // Simple loop to read remaining available data
        // Note: SslStream doesn't have DataAvailable property like NetworkStream.
        // We rely on the fact that GMP responses are usually sent in a continuous stream.
        // If the XML is incomplete, we might need to read more.
        
        // Heuristic: Check if we have a closing tag for the root element or common response end
        // This is not perfect but better than single read.
        var content = sb.ToString();
        while (!content.TrimEnd().EndsWith(">"))
        {
             // Give a small timeout for more data
             // If this hangs, it means we are waiting for data that isn't coming.
             // Protocol check: GMP is request-response.
             bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
             if (bytesRead == 0) break; // Connection closed
             
             sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
             content = sb.ToString();
        }
        
        return content;
    }

    private async Task<string?> GetDefaultPortListIdAsync(CancellationToken cancellationToken)
    {
        // Cache this in memory or just fetch every time (it's fast)
        var response = await SendGmpCommandAsync("<get_port_lists/>", cancellationToken);
        
        try 
        {
            var doc = XDocument.Parse(response);
            // Default to "All IANA assigned TCP" 33d0cd82-57c6-11e1-8ed1-406186ea4fc5
            // Or just pick the first one
            var portList = doc.Descendants("port_list")
                .FirstOrDefault(p => p.Element("name")?.Value?.Contains("All IANA assigned TCP") == true)
                ?? doc.Descendants("port_list").FirstOrDefault();
                
            return portList?.Attribute("id")?.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse GetPortLists response");
            return null;
        }
    }

    private async Task<string?> CreateTargetAsync(string host, CancellationToken cancellationToken)
    {
        var portListId = await GetDefaultPortListIdAsync(cancellationToken);
        if (string.IsNullOrEmpty(portListId))
        {
            _logger.LogError("Could not find any Port List in OpenVAS");
            return null;
        }

        var command = $@"<create_target>
                <name>Z-CEP Target {Guid.NewGuid():N}</name>
                <hosts>{host}</hosts>
                <port_list id=""{portListId}""/>
            </create_target>";

        var response = await SendGmpCommandAsync(command, cancellationToken);
        
        try 
        {
            var doc = XDocument.Parse(response);
            var root = doc.Root;
            
            if (root?.Attribute("status")?.Value != "201")
            {
                _logger.LogError("OpenVAS CreateTarget Failed. Status: {Status}, Text: {Text}, Raw: {Raw}", 
                    root?.Attribute("status")?.Value, 
                    root?.Attribute("status_text")?.Value,
                    response);
                return null;
            }
            
            return root?.Attribute("id")?.Value;
        }
        catch (Exception ex)
        {
             _logger.LogError(ex, "Failed to parse CreateTarget response: {Response}", response);
             return null;
        }
    }

    private async Task<string?> CreateTaskAsync(string name, string targetId, string configId, CancellationToken cancellationToken)
    {
        var command = $@"<create_task>
                <name>Z-CEP Scan {name} {DateTime.UtcNow:yyyyMMddHHmmss}</name>
                <target id=""{targetId}""/>
                <config id=""{configId}""/>
            </create_task>";

        var response = await SendGmpCommandAsync(command, cancellationToken);
        var doc = XDocument.Parse(response);
        return doc.Root?.Attribute("id")?.Value;
    }

    private async Task<string?> StartTaskAsync(string taskId, CancellationToken cancellationToken)
    {
        var command = $@"<start_task task_id=""{taskId}""/>";
        var response = await SendGmpCommandAsync(command, cancellationToken);
        var doc = XDocument.Parse(response);
        return doc.Descendants("report_id").FirstOrDefault()?.Value;
    }

    private async Task<string> GetTaskStatusAsync(string taskId, CancellationToken cancellationToken)
    {
        var command = $@"<get_tasks task_id=""{taskId}""/>";
        var response = await SendGmpCommandAsync(command, cancellationToken);
        var doc = XDocument.Parse(response);
        return doc.Descendants("status").FirstOrDefault()?.Value ?? "Unknown";
    }

    private async Task StopTaskAsync(string taskId, CancellationToken cancellationToken)
    {
        var command = $@"<stop_task task_id=""{taskId}""/>";
        await SendGmpCommandAsync(command, cancellationToken);
    }

    private async Task DeleteTaskAsync(string taskId, CancellationToken cancellationToken)
    {
        var command = $@"<delete_task task_id=""{taskId}"" ultimate=""1""/>";
        await SendGmpCommandAsync(command, cancellationToken);
    }

    private async Task DeleteTargetAsync(string targetId, CancellationToken cancellationToken)
    {
        var command = $@"<delete_target target_id=""{targetId}"" ultimate=""1""/>";
        await SendGmpCommandAsync(command, cancellationToken);
    }

    private async Task<List<OpenVasVulnerability>> GetReportResultsAsync(string reportId, CancellationToken cancellationToken)
    {
        var command = $@"<get_reports report_id=""{reportId}"" details=""1""/>";
        var response = await SendGmpCommandAsync(command, cancellationToken);
        
        return ParseReportXml(response);
    }

    private static List<OpenVasVulnerability> ParseReportXml(string xml)
    {
        var vulnerabilities = new List<OpenVasVulnerability>();

        try
        {
            var doc = XDocument.Parse(xml);
            var results = doc.Descendants("result");

            foreach (var result in results)
            {
                var severity = result.Element("severity")?.Value ?? "0";
                if (decimal.TryParse(severity, out var severityNum) && severityNum < 0.1m)
                    continue; // Skip log/info entries

                var nvt = result.Element("nvt");
                var host = result.Element("host");

                var vuln = new OpenVasVulnerability
                {
                    Id = nvt?.Attribute("oid")?.Value ?? "",
                    Name = nvt?.Element("name")?.Value ?? "Unknown",
                    Description = result.Element("description")?.Value,
                    Host = host?.Value ?? "",
                    Port = ParsePort(result.Element("port")?.Value),
                    Protocol = ParseProtocol(result.Element("port")?.Value),
                    Severity = severity,
                    CvssScore = decimal.TryParse(severity, out var cvss) ? cvss : null,
                    Solution = nvt?.Element("solution")?.Value,
                    Cves = nvt?.Element("refs")?.Elements("ref")
                        .Where(r => r.Attribute("type")?.Value == "cve")
                        .Select(r => r.Attribute("id")?.Value ?? "")
                        .Where(s => !string.IsNullOrEmpty(s))
                        .ToList() ?? new List<string>()
                };

                vulnerabilities.Add(vuln);
            }
        }
        catch (Exception)
        {
            // Log parsing error
        }

        return vulnerabilities;
    }

    private static int ParsePort(string? portString)
    {
        if (string.IsNullOrEmpty(portString)) return 0;
        var parts = portString.Split('/');
        return int.TryParse(parts[0], out var port) ? port : 0;
    }

    private static string ParseProtocol(string? portString)
    {
        if (string.IsNullOrEmpty(portString)) return "tcp";
        var parts = portString.Split('/');
        return parts.Length > 1 ? parts[1].ToLower() : "tcp";
    }

    private static string GenerateFindingHash(Guid assetId, OpenVasVulnerability vuln)
    {
        var data = $"{assetId}|{vuln.Id}|{vuln.Host}|{vuln.Port}|openvas";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static FindingSeverity ParseSeverity(string severity, decimal? cvssScore)
    {
        var score = cvssScore ?? 0;
        
        return score switch
        {
            >= 9.0m => FindingSeverity.Critical,
            >= 7.0m => FindingSeverity.High,
            >= 4.0m => FindingSeverity.Medium,
            >= 0.1m => FindingSeverity.Low,
            _ => FindingSeverity.Info
        };
    }

    private static decimal CalculateRiskScore(Finding finding, Asset asset)
    {
        var baseScore = finding.CvssScore ?? (finding.Severity switch
        {
            FindingSeverity.Critical => 9.0m,
            FindingSeverity.High => 7.0m,
            FindingSeverity.Medium => 5.0m,
            FindingSeverity.Low => 3.0m,
            _ => 1.0m
        });

        var criticalityFactor = asset.Criticality switch
        {
            CriticalityLevel.Critical => 1.5m,
            CriticalityLevel.High => 1.2m,
            CriticalityLevel.Medium => 1.0m,
            CriticalityLevel.Low => 0.8m,
            _ => 1.0m
        };

        var exposureFactor = asset.InternetExposed ? 1.3m : 1.0m;

        var rawScore = baseScore * criticalityFactor * exposureFactor;
        return Math.Min(Math.Round(rawScore, 1), 10.0m);
    }
}
