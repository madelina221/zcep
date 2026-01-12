using System.Net.Http.Headers;
using System.Text;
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
/// Azure OpenAI configuration
/// </summary>
public class OpenAiConfig
{
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string DeploymentName { get; set; } = "gpt-4o";
    public string ApiVersion { get; set; } = "2024-12-01-preview";
    public int MaxTokens { get; set; } = 3000;
    public double Temperature { get; set; } = 0.3;
    public bool IsAzure { get; set; } = true;
}

/// <summary>
/// Interface for AI-powered security analysis
/// </summary>
public interface IAiService
{
    Task<AiAnalysisResult> AnalyzeFindingAsync(Finding finding, CancellationToken cancellationToken = default);
    Task<AiAnalysisResult> AnalyzeFindingsAsync(IEnumerable<Finding> findings, CancellationToken cancellationToken = default);
    Task<string> GenerateRemediationPlanAsync(Finding finding, CancellationToken cancellationToken = default);
    Task<string> GenerateExecutiveSummaryAsync(IEnumerable<Finding> findings, CancellationToken cancellationToken = default);
    Task<AiStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// AI analysis result
/// </summary>
public record AiAnalysisResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? RiskExplanation { get; init; }
    public string? BusinessImpact { get; init; }
    public string? TechnicalDetails { get; init; }
    public string? RemediationSteps { get; init; }
    public int? PriorityScore { get; init; }
    public List<string> References { get; init; } = new();
    public DateTime AnalyzedAt { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// AI service status
/// </summary>
public record AiStatus
{
    public bool IsConnected { get; init; }
    public string? Model { get; init; }
    public string? Error { get; init; }
}

/// <summary>
/// Azure OpenAI service implementation for security analysis
/// </summary>
public class AiService : IAiService
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<AiService> _logger;
    private readonly OpenAiConfig _config;
    private readonly HttpClient _httpClient;

    public AiService(
        ZCepDbContext context,
        ILogger<AiService> logger,
        IOptions<OpenAiConfig> config,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _logger = logger;
        _config = config.Value;
        _httpClient = httpClientFactory.CreateClient("OpenAI");
        
        ConfigureHttpClient();
    }

    private void ConfigureHttpClient()
    {
        if (_config.IsAzure)
        {
            _httpClient.BaseAddress = new Uri(_config.Endpoint);
            _httpClient.DefaultRequestHeaders.Add("api-key", _config.ApiKey);
        }
        else
        {
            _httpClient.BaseAddress = new Uri("https://api.openai.com/v1/");
            _httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", _config.ApiKey);
        }
        
        _httpClient.Timeout = TimeSpan.FromMinutes(2);
    }

    public async Task<AiStatus> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Simple test call
            var response = await CallOpenAiAsync("You are a test. Reply with 'OK'.", cancellationToken);
            
            return new AiStatus
            {
                IsConnected = true,
                Model = _config.DeploymentName
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to OpenAI");
            return new AiStatus
            {
                IsConnected = false,
                Error = ex.Message
            };
        }
    }

    public async Task<AiAnalysisResult> AnalyzeFindingAsync(Finding finding, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Analyzing finding {FindingId} with AI", finding.Id);

            var prompt = BuildFindingAnalysisPrompt(finding);
            var response = await CallOpenAiAsync(prompt, cancellationToken);
            
            var result = ParseAnalysisResponse(response);
            
            // Save AI analysis to finding
            finding.AiAnalysis = JsonDocument.Parse(JsonSerializer.Serialize(result));
            await _context.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("AI analysis completed for finding {FindingId}", finding.Id);
            
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI analysis failed for finding {FindingId}", finding.Id);
            return new AiAnalysisResult
            {
                Success = false,
                Error = ex.Message
            };
        }
    }

    public async Task<AiAnalysisResult> AnalyzeFindingsAsync(IEnumerable<Finding> findings, CancellationToken cancellationToken = default)
    {
        try
        {
            var findingsList = findings.ToList();
            _logger.LogInformation("Analyzing {Count} findings with AI", findingsList.Count);

            var prompt = BuildBulkAnalysisPrompt(findingsList);
            var response = await CallOpenAiAsync(prompt, cancellationToken);
            
            return ParseAnalysisResponse(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Bulk AI analysis failed");
            return new AiAnalysisResult
            {
                Success = false,
                Error = ex.Message
            };
        }
    }

    public async Task<string> GenerateRemediationPlanAsync(Finding finding, CancellationToken cancellationToken = default)
    {
        try
        {
            var prompt = $@"You are a senior security engineer. Generate a detailed remediation plan for this vulnerability:

**Vulnerability:** {finding.Title}
**Severity:** {finding.Severity}
**CVSS Score:** {finding.CvssScore}
**Description:** {finding.Description}
**Affected Endpoint:** {finding.Endpoint}
**Current Hint:** {finding.RemediationHint}

Provide:
1. Step-by-step remediation instructions
2. Code examples if applicable
3. Testing recommendations
4. Prevention measures for future

Format the response in Markdown.";

            return await CallOpenAiAsync(prompt, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate remediation plan for finding {FindingId}", finding.Id);
            return $"Error generating remediation plan: {ex.Message}";
        }
    }

    public async Task<string> GenerateExecutiveSummaryAsync(IEnumerable<Finding> findings, CancellationToken cancellationToken = default)
    {
        try
        {
            var findingsList = findings.ToList();
            
            var summary = new
            {
                Total = findingsList.Count,
                Critical = findingsList.Count(f => f.Severity == FindingSeverity.Critical),
                High = findingsList.Count(f => f.Severity == FindingSeverity.High),
                Medium = findingsList.Count(f => f.Severity == FindingSeverity.Medium),
                Low = findingsList.Count(f => f.Severity == FindingSeverity.Low),
                TopVulnerabilities = findingsList
                    .Where(f => f.Severity >= FindingSeverity.High)
                    .Take(5)
                    .Select(f => new { f.Title, f.Severity, f.VulnerabilityId })
                    .ToList()
            };

            var prompt = $@"You are a CISO preparing a security report for executive leadership. Generate a concise executive summary based on these scan results:

**Scan Statistics:**
- Total Findings: {summary.Total}
- Critical: {summary.Critical}
- High: {summary.High}
- Medium: {summary.Medium}
- Low: {summary.Low}

**Top Critical/High Findings:**
{string.Join("\n", summary.TopVulnerabilities.Select(v => $"- {v.Title} ({v.Severity})"))}

Write a 2-3 paragraph executive summary that:
1. Highlights the overall security posture
2. Identifies key risks and business impact
3. Provides strategic recommendations

Use professional, non-technical language suitable for C-level executives.";

            return await CallOpenAiAsync(prompt, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate executive summary");
            return $"Error generating executive summary: {ex.Message}";
        }
    }

    private string BuildFindingAnalysisPrompt(Finding finding)
    {
        return $@"You are an expert security analyst. Analyze this security vulnerability finding:

**Finding Details:**
- Title: {finding.Title}
- Vulnerability ID: {finding.VulnerabilityId}
- Severity: {finding.Severity}
- CVSS Score: {finding.CvssScore}
- CVSS Vector: {finding.CvssVector}
- Description: {finding.Description}
- Affected Endpoint: {finding.Endpoint}
- HTTP Method: {finding.Method}
- Affected Parameter: {finding.Parameter}
- Scanner: {finding.ScannerType}
- Occurrence Count: {finding.OccurrenceCount}

Provide a JSON response with this EXACT structure:
{{
    ""riskExplanation"": ""Clear explanation of the security risk in 2-3 sentences"",
    ""businessImpact"": ""Potential business impact if exploited"",
    ""technicalDetails"": ""Technical explanation of the vulnerability"",
    ""remediationSteps"": ""Step-by-step remediation instructions"",
    ""priorityScore"": 1-10 (10 being most urgent to fix),
    ""references"": [""Reference URL 1"", ""Reference URL 2""]
}}

Respond ONLY with the JSON object, no additional text.";
    }

    private string BuildBulkAnalysisPrompt(List<Finding> findings)
    {
        var findingsSummary = string.Join("\n", findings.Take(20).Select(f => 
            $"- {f.Title} ({f.Severity}, Score: {f.CvssScore ?? 0})"));

        return $@"You are a security analyst. Analyze these vulnerability findings and provide an overall assessment:

**Findings ({findings.Count} total, showing top 20):**
{findingsSummary}

**Severity Distribution:**
- Critical: {findings.Count(f => f.Severity == FindingSeverity.Critical)}
- High: {findings.Count(f => f.Severity == FindingSeverity.High)}
- Medium: {findings.Count(f => f.Severity == FindingSeverity.Medium)}
- Low: {findings.Count(f => f.Severity == FindingSeverity.Low)}

Provide a JSON response:
{{
    ""riskExplanation"": ""Overall security risk assessment"",
    ""businessImpact"": ""Potential business impact of these vulnerabilities"",
    ""technicalDetails"": ""Common themes and attack vectors identified"",
    ""remediationSteps"": ""Prioritized remediation plan"",
    ""priorityScore"": 1-10 overall urgency,
    ""references"": [""Relevant security resources""]
}}

Respond ONLY with the JSON object.";
    }

    private AiAnalysisResult ParseAnalysisResponse(string response)
    {
        try
        {
            // Try to extract JSON from the response
            var jsonStart = response.IndexOf('{');
            var jsonEnd = response.LastIndexOf('}');
            
            if (jsonStart >= 0 && jsonEnd > jsonStart)
            {
                var jsonStr = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var parsed = JsonSerializer.Deserialize<AiAnalysisResult>(jsonStr, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                if (parsed != null)
                {
                    return parsed with { Success = true };
                }
            }
            
            // Fallback: return raw response as explanation
            return new AiAnalysisResult
            {
                Success = true,
                RiskExplanation = response
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse AI response as JSON");
            return new AiAnalysisResult
            {
                Success = true,
                RiskExplanation = response
            };
        }
    }

    private async Task<string> CallOpenAiAsync(string prompt, CancellationToken cancellationToken)
    {
        var requestBody = new
        {
            messages = new[]
            {
                new { role = "system", content = "You are a security expert assistant helping analyze vulnerabilities and providing remediation guidance." },
                new { role = "user", content = prompt }
            },
            max_tokens = _config.MaxTokens,
            temperature = _config.Temperature
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        string endpoint;
        if (_config.IsAzure)
        {
            endpoint = $"/openai/deployments/{_config.DeploymentName}/chat/completions?api-version={_config.ApiVersion}";
        }
        else
        {
            endpoint = "/chat/completions";
        }

        var response = await _httpClient.PostAsync(endpoint, content, cancellationToken);
        
        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("OpenAI API error: {StatusCode} - {Response}", response.StatusCode, responseContent);
            throw new HttpRequestException($"OpenAI API error: {response.StatusCode} - {responseContent}");
        }

        var responseJson = JsonDocument.Parse(responseContent);
        var messageContent = responseJson.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return messageContent ?? string.Empty;
    }
}
