using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public class SemgrepService : ISemgrepService
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<SemgrepService> _logger;

    public SemgrepService(ZCepDbContext context, ILogger<SemgrepService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Finding>> ScanRepositoryAsync(string repositoryPath, Guid scanRunId, Guid assetId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting Semgrep scan for path: {Path}", repositoryPath);

        var findings = new List<Finding>();
        string outputFile = Path.Combine(Path.GetTempPath(), $"semgrep-output-{scanRunId}.json");

        try
        {
            // Prepare Semgrep command
            // semgrep scan --config=auto --json -o output.json <path>
            // Note: In Docker, we assume 'semgrep' is in PATH.
            
            var psi = new ProcessStartInfo
            {
                FileName = "semgrep",
                Arguments = $"scan --config=auto --json --output \"{outputFile}\" \"{repositoryPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var process = new Process { StartInfo = psi };
            
            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            process.OutputDataReceived += (s, e) => { if (e.Data != null) outputBuilder.AppendLine(e.Data); };
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) errorBuilder.AppendLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                _logger.LogWarning("Semgrep exited with code {Code}. Stderr: {Error}", process.ExitCode, errorBuilder);
                // Semgrep might exit with non-zero on findings? No, usually 0 unless error or --error on findings.
                // Depending on version, if config invalid it fails.
            }
            
            if (File.Exists(outputFile))
            {
                var jsonContent = await File.ReadAllTextAsync(outputFile, cancellationToken);
                findings = ParseSemgrepOutput(jsonContent, scanRunId, assetId, tenantId);
            }
            else
            {
                _logger.LogError("Semgrep output file not found: {File}", outputFile);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute Semgrep scan");
            throw;
        }
        finally
        {
            if (File.Exists(outputFile))
            {
                try { File.Delete(outputFile); } catch { /* ignore */ }
            }
        }

        return findings;
    }

    private List<Finding> ParseSemgrepOutput(string json, Guid scanRunId, Guid assetId, Guid tenantId)
    {
        // Semgrep JSON format:
        // { "results": [ { "check_id": "...", "path": "...", "start": { "line": ... }, "extra": { "severity": "...", "message": "..." } } ] }

        var findings = new List<Finding>();
        
        try 
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("results", out var results))
            {
                foreach (var result in results.EnumerateArray())
                {
                    var checkId = result.GetProperty("check_id").GetString() ?? "unknown";
                    var path = result.GetProperty("path").GetString() ?? "unknown";
                    
                    var extra = result.GetProperty("extra");
                    var message = extra.GetProperty("message").GetString();
                    var severityRaw = extra.GetProperty("severity").GetString(); // ERROR, WARNING, INFO

                    var line = 0;
                    if (result.TryGetProperty("start", out var start) && start.TryGetProperty("line", out var l))
                    {
                        line = l.GetInt32();
                    }

                    var severity = MapSeverity(severityRaw);
                    
                    var finding = new Finding
                    {
                        TenantId = tenantId,
                        ScanRunId = scanRunId,
                        AssetId = assetId,
                        ScannerType = ScannerType.Semgrep,
                        FindingHash = ComputeHash(assetId, checkId, path, line),
                        Title = checkId,
                        Description = message,
                        Endpoint = $"{path}:{line}",
                        Severity = severity,
                        Status = FindingStatus.New,
                        FirstSeenAt = DateTime.UtcNow,
                        LastSeenAt = DateTime.UtcNow
                    };
                    
                    // Basic risk score
                    finding.RiskScore = severity == FindingSeverity.Critical ? 9.0m : 
                                       severity == FindingSeverity.High ? 7.0m : 5.0m;

                    findings.Add(finding);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Semgrep JSON");
        }

        return findings;
    }

    private FindingSeverity MapSeverity(string? severity)
    {
        return severity?.ToUpper() switch
        {
            "ERROR" => FindingSeverity.High,
            "WARNING" => FindingSeverity.Medium,
            "INFO" => FindingSeverity.Low,
            _ => FindingSeverity.Info
        };
    }

    private string ComputeHash(Guid assetId, string checkId, string path, int line)
    {
        var input = $"{assetId}-{checkId}-{path}-{line}";
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
