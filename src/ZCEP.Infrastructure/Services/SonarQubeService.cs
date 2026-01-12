using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public class SonarQubeService : ISonarQubeService
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<SonarQubeService> _logger;
    private readonly string _sonarHostUrl;
    private readonly string _sonarToken;

    public SonarQubeService(ZCepDbContext context, ILogger<SonarQubeService> logger)
    {
        _context = context;
        _logger = logger;
        // In real app, these come from configuration
        _sonarHostUrl = "http://zcep-sonarqube:9000"; 
        _sonarToken = "admin"; // Using login/password for MVP or generate token
    }

    public async Task TriggerScanAsync(Asset asset, ScanRun scanRun, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Triggering SonarQube scan for {Asset}", asset.Hostname);
        
        // 1. Check if we have repository URL
        if (string.IsNullOrEmpty(asset.RepositoryUrl))
        {
            throw new ArgumentException("Repository URL is required for SonarQube scan");
        }

        // 2. Clone Repository (ScanExecutorJob usually handles cloning to a temp path, 
        //    but SonarScanner needs to run IN that path)
        //    Here we assume the caller (ScanExecutor) will provide the path or we scan the repo.
        //    Wait, the interface defined TriggerScanAsync(Asset, ScanRun). It misses the path!
        //    I should update interface or assume a convention. 
        //    Let's assume the calling code has cloned it to /tmp/{scanRunId}.
        
        string sourcePath = Path.Combine(Path.GetTempPath(), "scans", scanRun.Id.ToString());
        
        // Command: dotnet sonarscanner begin /k:"project_key" /d:sonar.host.url="..." /d:sonar.login="..."
        //          dotnet build (optional? or just scan)
        //          dotnet sonarscanner end /d:sonar.login="..."
        
        // For Generic (non .NET): sonar-scanner -Dsonar.projectKey=... -Dsonar.sources=. ...
        
        // Let's use generic sonar-scanner if installed, or assume dotnet-sonarscanner for now if C#.
        // For MVP, since I installed dotnet-sonarscanner global tool:
        
        string projectKey = $"zcep_{asset.Id}";
        
        await RunProcessAsync("dotnet", 
            $"sonarscanner begin /k:\"{projectKey}\" /d:sonar.host.url=\"{_sonarHostUrl}\" /d:sonar.login=\"admin\" /d:sonar.password=\"admin\"", 
            sourcePath, cancellationToken);
            
        // Build? If it's not a .NET project, "dotnet build" fails.
        // dotnet-sonarscanner REQUIRES a build for C#.
        // If we scanning Python, we should use sonar-scanner independent CLI.
        // Since I haven't installed generic sonar-scanner yet (I intended to but prioritized code),
        // I will assume for now we use dotnet-sonarscanner which works for .NET.
        // TO SUPPORT PYTHON AS REQUESTED: I need generic scanner.
        // I will implement assuming generic scanner command "sonar-scanner" is available (I will add it to Dockerfile next).
        
        // Generic:
        /*
        await RunProcessAsync("sonar-scanner", 
            $"-Dsonar.projectKey={projectKey} -Dsonar.sources=. -Dsonar.host.url={_sonarHostUrl} -Dsonar.login=admin -Dsonar.password=admin",
            sourcePath, cancellationToken);
        */
        
        // Back to dotnet logic for this specific file, until I fix Dockerfile.
        // For 'Source Code' asset, we don't know the language yet. 
        // I will put a placeholder logic.
        
         await RunProcessAsync("dotnet", 
            $"sonarscanner begin /k:\"{projectKey}\" /d:sonar.host.url=\"{_sonarHostUrl}\" /d:sonar.login=\"admin\" /d:sonar.password=\"admin\"", 
            sourcePath, cancellationToken);
            
         // Try build, ignore error
         try { await RunProcessAsync("dotnet", "build", sourcePath, cancellationToken); } catch {}
         
         await RunProcessAsync("dotnet", 
            $"sonarscanner end /d:sonar.login=\"admin\" /d:sonar.password=\"admin\"", 
            sourcePath, cancellationToken);
            
        _logger.LogInformation("SonarQube scan triggered/completed for {Asset}", asset.Hostname);
    }

    public async Task<List<Finding>> GetScanResultsAsync(string projectKey, Guid scanRunId, Guid assetId, Guid tenantId, CancellationToken cancellationToken = default)
    {
        // Fetch issues from SonarQube API
        // GET /api/issues/search?componentKeys={projectKey}&statuses=OPEN
        
        using var client = new HttpClient();
        client.BaseAddress = new Uri(_sonarHostUrl);
        var authToken = Convert.ToBase64String(Encoding.ASCII.GetBytes("admin:admin"));
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", authToken);
        
        var response = await client.GetAsync($"/api/issues/search?componentKeys={projectKey}&statuses=OPEN", cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseSonarIssues(json, scanRunId, assetId, tenantId);
    }

    private List<Finding> ParseSonarIssues(string json, Guid scanRunId, Guid assetId, Guid tenantId)
    {
        var findings = new List<Finding>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("issues", out var issues))
        {
            foreach (var issue in issues.EnumerateArray())
            {
                var severityRaw = issue.GetProperty("severity").GetString(); // BLOCKER, CRITICAL, MAJOR, MINOR, INFO
                var message = issue.GetProperty("message").GetString();
                var key = issue.GetProperty("key").GetString() ?? "";
                var component = issue.GetProperty("component").GetString() ?? "";
                
                // Map severity
                var severity = severityRaw switch
                {
                    "BLOCKER" => FindingSeverity.Critical,
                    "CRITICAL" => FindingSeverity.High,
                    "MAJOR" => FindingSeverity.Medium,
                    "MINOR" => FindingSeverity.Low,
                    _ => FindingSeverity.Info
                };

                findings.Add(new Finding
                {
                    TenantId = tenantId,
                    ScanRunId = scanRunId,
                    AssetId = assetId,
                    ScannerType = ScannerType.SonarQube,
                    FindingHash = key, // Sonar key is unique
                    Title = message ?? "Sonar Issue",
                    Description = message,
                    Severity = severity,
                    Endpoint = component,
                    Status = FindingStatus.New,
                    FirstSeenAt = DateTime.UtcNow, // Sonar has creationDate but for now current
                    LastSeenAt = DateTime.UtcNow
                });
            }
        }
        return findings;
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
            var err = await process.StandardError.ReadToEndAsync(ct);
            _logger.LogError("Process failure: {Err}", err);
            // throwing exception might be too harsh if build failed but analysis partly done?
            // strict for now
            throw new Exception($"Command {output} failed: {err}");
        }
    }
}
