using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.DTOs;
using ZCEP.Domain.Entities;
using ZCEP.Infrastructure.Data;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SettingsController : ControllerBase
{
    private readonly ISettingsService _settingsService;
    private readonly IScanSchedulerService _scanSchedulerService;

    public SettingsController(ISettingsService settingsService, IScanSchedulerService scanSchedulerService)
    {
        _settingsService = settingsService;
        _scanSchedulerService = scanSchedulerService;
    }

    /// <summary>
    /// Get all settings by category
    /// </summary>
    [HttpGet("{category}")]
    [ProducesResponseType(typeof(ApiResponse<SettingsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByCategory(string category, CancellationToken cancellationToken)
    {
        var settings = await _settingsService.GetCategoryAsync(category, cancellationToken);
        var categoryLower = category.ToLower();

        // Ensure default keys exist in the response
        if (categoryLower == "general")
        {
            settings["riskScoreThreshold"] = settings.ContainsKey("riskScoreThreshold") ? int.Parse(settings["riskScoreThreshold"].ToString()!) : 80;
            settings["autoEscalation"] = settings.ContainsKey("autoEscalation") ? bool.Parse(settings["autoEscalation"].ToString()!) : true;
            settings["retentionDays"] = settings.ContainsKey("retentionDays") ? int.Parse(settings["retentionDays"].ToString()!) : 90;
        }
        else if (categoryLower == "notifications")
        {
            settings["emailEnabled"] = settings.ContainsKey("emailEnabled") ? bool.Parse(settings["emailEnabled"].ToString()!) : true;
            settings["emailRecipients"] = settings.ContainsKey("emailRecipients") ? settings["emailRecipients"] : "";
            settings["slackEnabled"] = settings.ContainsKey("slackEnabled") ? bool.Parse(settings["slackEnabled"].ToString()!) : false;
            settings["slackWebhookUrl"] = settings.ContainsKey("slackWebhookUrl") ? settings["slackWebhookUrl"] : "";
            settings["criticalOnly"] = settings.ContainsKey("criticalOnly") ? bool.Parse(settings["criticalOnly"].ToString()!) : false;
        }
        else if (categoryLower == "scanning")
        {
             settings["maxConcurrentScans"] = settings.ContainsKey("maxConcurrentScans") ? int.Parse(settings["maxConcurrentScans"].ToString()!) : 3;
             settings["scanTimeoutMinutes"] = settings.ContainsKey("scanTimeoutMinutes") ? int.Parse(settings["scanTimeoutMinutes"].ToString()!) : 120;
             settings["autoScheduleEnabled"] = settings.ContainsKey("autoScheduleEnabled") ? bool.Parse(settings["autoScheduleEnabled"].ToString()!) : true;
        }

        return Ok(new ApiResponse<SettingsDto>
        {
            Data = new SettingsDto { Category = categoryLower, Values = settings },
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Update settings for a category
    /// </summary>
    [HttpPut("{category}")]
    [ProducesResponseType(typeof(ApiResponse<SettingsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateByCategory(
        string category, 
        [FromBody] UpdateSettingsRequest request, 
        CancellationToken cancellationToken)
    {
        var userId = User.Identity?.Name ?? "system";
        var categoryLower = category.ToLower();

        foreach (var kvp in request.Values)
        {
            if (kvp.Value != null)
            {
                await _settingsService.SetValueAsync(categoryLower, kvp.Key, kvp.Value, userId, cancellationToken);
            }
        }
        
        // Trigger scheduler update if scanning settings changed
        if (categoryLower == "scanning")
        {
            await _scanSchedulerService.SyncGlobalSchedulesAsync(cancellationToken);
        }

        return await GetByCategory(category, cancellationToken);
    }
    
    [HttpPost("test-email")]
    public async Task<IActionResult> TestEmail([FromBody] TestEmailRequest request, CancellationToken cancellationToken)
    {
        try 
        {
            var service = HttpContext.RequestServices.GetRequiredService<INotificationService>();
            await service.SendTestEmailAsync(request.To, cancellationToken);
            return Ok(new { message = "Test email sent successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Failed to send test email: {ex.Message}" });
        }
    }

    [HttpPost("test-slack")]
    public async Task<IActionResult> TestSlack([FromBody] TestSlackRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var service = HttpContext.RequestServices.GetRequiredService<INotificationService>();
            await service.SendTestSlackAsync(request.Channel, cancellationToken);
            return Ok(new { message = "Test Slack notification sent successfully" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Failed to send test slack: {ex.Message}" });
        }
    }
}

// DTOs defined in NotificationsController or shared namespace
// public record TestEmailRequest(string To);
// public record TestSlackRequest(string? Channel);

// DTOs
public record SettingsDto
{
    public string Category { get; init; } = string.Empty;
    public IDictionary<string, object> Values { get; init; } = new Dictionary<string, object>();
}

public record UpdateSettingsRequest
{
    public IDictionary<string, object?> Values { get; init; } = new Dictionary<string, object?>();
}
