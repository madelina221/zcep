using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Notification configuration
/// </summary>
public class NotificationConfig
{
    // Email settings
    public string SmtpHost { get; set; } = "smtp.office365.com";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUsername { get; set; } = "";
    public string SmtpPassword { get; set; } = "";
    public string FromEmail { get; set; } = "noreply@company.com";
    public string FromName { get; set; } = "Z-CEP Security Platform";
    public bool EnableSsl { get; set; } = true;

    // Slack settings
    public string SlackWebhookUrl { get; set; } = "";
    public string SlackChannel { get; set; } = "#security-alerts";

    // Alert thresholds
    public int CriticalFindingThreshold { get; set; } = 0; // Alert on any critical
    public int HighFindingThreshold { get; set; } = 5; // Alert when >= 5 high findings
}

/// <summary>
/// Notification interface
/// </summary>
public interface INotificationService
{
    Task SendEmailAsync(EmailNotification notification, CancellationToken cancellationToken = default);
    Task SendSlackAsync(SlackNotification notification, CancellationToken cancellationToken = default);
    Task SendTestEmailAsync(string to, CancellationToken cancellationToken = default);
    Task SendTestSlackAsync(string? channel, CancellationToken cancellationToken = default);
    Task NotifyScanCompleteAsync(ScanRun scan, int criticalCount, int highCount, CancellationToken cancellationToken = default);
    Task NotifyCriticalFindingAsync(Finding finding, Asset asset, CancellationToken cancellationToken = default);
}

public record EmailNotification
{
    public List<string> To { get; init; } = new();
    public List<string> Cc { get; init; } = new();
    public string Subject { get; init; } = "";
    public string Body { get; init; } = "";
    public bool IsHtml { get; init; } = true;
}

public record SlackNotification
{
    public string Channel { get; init; } = "";
    public string Text { get; init; } = "";
    public string? IconEmoji { get; init; }
    public List<SlackAttachment> Attachments { get; init; } = new();
}

public record SlackAttachment
{
    public string Color { get; init; } = "";
    public string Title { get; init; } = "";
    public string? TitleLink { get; init; }
    public string Text { get; init; } = "";
    public List<SlackField> Fields { get; init; } = new();
    public long Ts { get; init; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}

public record SlackField
{
    public string Title { get; init; } = "";
    public string Value { get; init; } = "";
    public bool Short { get; init; } = true;
}

/// <summary>
/// Notification service implementation
/// </summary>
public class NotificationService : INotificationService
{
    private readonly ISettingsService _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ISettingsService settings,
        IHttpClientFactory httpClientFactory,
        ILogger<NotificationService> logger)
    {
        _settings = settings;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SendEmailAsync(EmailNotification notification, CancellationToken cancellationToken = default)
    {
        var smtpHost = await _settings.GetValueAsync("notifications", "smtpHost", "smtp.office365.com", cancellationToken);
        
        if (string.IsNullOrEmpty(smtpHost) || !notification.To.Any())
        {
            _logger.LogWarning("Email notification skipped: SMTP not configured or no recipients");
            return;
        }

        try
        {
            var smtpPort = await _settings.GetValueAsync("notifications", "smtpPort", 587, cancellationToken);
            var enableSsl = await _settings.GetValueAsync("notifications", "enableSsl", true, cancellationToken);
            var username = await _settings.GetValueAsync("notifications", "smtpUsername", "", cancellationToken);
            var password = await _settings.GetValueAsync("notifications", "smtpPassword", "", cancellationToken);
            var fromEmail = await _settings.GetValueAsync("notifications", "fromEmail", "noreply@company.com", cancellationToken);
            var fromName = await _settings.GetValueAsync("notifications", "fromName", "Z-CEP Security Platform", cancellationToken);

            using var client = new SmtpClient(smtpHost, smtpPort)
            {
                EnableSsl = enableSsl,
                Credentials = new NetworkCredential(username, password)
            };

            var message = new MailMessage
            {
                From = new MailAddress(fromEmail, fromName),
                Subject = notification.Subject,
                Body = notification.Body,
                IsBodyHtml = notification.IsHtml
            };

            foreach (var to in notification.To)
            {
                message.To.Add(to);
            }

            foreach (var cc in notification.Cc)
            {
                message.CC.Add(cc);
            }

            await client.SendMailAsync(message, cancellationToken);

            _logger.LogInformation("Email sent: {Subject} to {Recipients}", 
                notification.Subject, string.Join(", ", notification.To));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email: {Subject}", notification.Subject);
        }
    }

    public async Task SendTestEmailAsync(string to, CancellationToken cancellationToken = default)
    {
        var notification = new EmailNotification
        {
            To = new List<string> { to },
            Subject = "Z-CEP Test Notification",
            Body = @"
<html>
<body>
    <h1>Test Notification</h1>
    <p>This is a test email from Z-CEP Security Platform.</p>
    <p>If you received this, your email configuration is working correctly.</p>
    <br>
    <p>Timestamp: " + DateTime.UtcNow.ToString("g") + @"</p>
</body>
</html>"
        };
        
        await SendEmailAsync(notification, cancellationToken);
    }

    public async Task SendTestSlackAsync(string? channel, CancellationToken cancellationToken = default)
    {
        var notification = new SlackNotification
        {
            Channel = channel ?? "",
            Text = "Test Notification from Z-CEP",
            Attachments = new List<SlackAttachment>
            {
                new SlackAttachment
                {
                    Color = "#28a745",
                    Title = "Configuration Test",
                    Text = "If you see this message, your Slack integration is working correctly.",
                    Fields = new List<SlackField>
                    {
                        new SlackField { Title = "Timestamp", Value = DateTime.UtcNow.ToString("g") }
                    }
                }
            }
        };
        
        await SendSlackAsync(notification, cancellationToken);
    }

    public async Task SendSlackAsync(SlackNotification notification, CancellationToken cancellationToken = default)
    {
        var webhookUrl = await _settings.GetValueAsync("notifications", "slackWebhookUrl", "", cancellationToken);
        var defaultChannel = await _settings.GetValueAsync("notifications", "slackChannel", "#security-alerts", cancellationToken);

        if (string.IsNullOrEmpty(webhookUrl))
        {
            _logger.LogWarning("Slack notification skipped: webhook not configured");
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient();

            var payload = new
            {
                channel = !string.IsNullOrEmpty(notification.Channel) ? notification.Channel : defaultChannel,
                text = notification.Text,
                icon_emoji = notification.IconEmoji ?? ":shield:",
                attachments = notification.Attachments.Select(a => new
                {
                    color = a.Color,
                    title = a.Title,
                    title_link = a.TitleLink,
                    text = a.Text,
                    fields = a.Fields.Select(f => new
                    {
                        title = f.Title,
                        value = f.Value,
                        @short = f.Short
                    }),
                    ts = a.Ts
                })
            };

            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            var response = await client.PostAsync(webhookUrl, content, cancellationToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("Slack notification sent to {Channel}", notification.Channel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Slack notification");
            throw; // Re-throw to let the caller (test endpoint) know it failed
        }
    }

    public async Task NotifyScanCompleteAsync(ScanRun scan, int criticalCount, int highCount, CancellationToken cancellationToken = default)
    {
        var critThreshold = await _settings.GetValueAsync("notifications", "criticalFindingThreshold", 0, cancellationToken);
        var highThreshold = await _settings.GetValueAsync("notifications", "highFindingThreshold", 5, cancellationToken);

        // Check if notification is needed
        if (criticalCount < critThreshold && highCount < highThreshold)
        {
            return;
        }

        var severity = criticalCount > 0 ? "CRITICAL" : "HIGH";
        var color = criticalCount > 0 ? "#dc3545" : "#fd7e14"; // red or orange

        // Send Slack notification
        var slackNotification = new SlackNotification
        {
            Text = $":warning: Security Scan Alert - {scan.ScanName}",
            Attachments = new List<SlackAttachment>
            {
                new SlackAttachment
                {
                    Color = color,
                    Title = $"Scan Completed: {scan.ScanName}",
                    Text = $"Scanner: {scan.ScannerType}\nTotal Findings: {scan.FindingCount}",
                    Fields = new List<SlackField>
                    {
                        new SlackField { Title = "Critical", Value = criticalCount.ToString() },
                        new SlackField { Title = "High", Value = highCount.ToString() },
                        new SlackField { Title = "Status", Value = scan.Status.ToString() },
                        new SlackField { Title = "Duration", Value = GetDuration(scan) }
                    }
                }
            }
        };

        await SendSlackAsync(slackNotification, cancellationToken);

        _logger.LogInformation(
            "Scan complete notification sent: {ScanName} with {Critical} critical, {High} high findings",
            scan.ScanName, criticalCount, highCount);
    }

    public async Task NotifyCriticalFindingAsync(Finding finding, Asset asset, CancellationToken cancellationToken = default)
    {
        if (finding.Severity != FindingSeverity.Critical)
        {
            return;
        }

        // Slack notification
        var slackNotification = new SlackNotification
        {
            Text = $":rotating_light: CRITICAL Vulnerability Detected!",
            Attachments = new List<SlackAttachment>
            {
                new SlackAttachment
                {
                    Color = "#dc3545",
                    Title = finding.Title,
                    Text = finding.Description ?? "No description available",
                    Fields = new List<SlackField>
                    {
                        new SlackField { Title = "Asset", Value = asset.Hostname },
                        new SlackField { Title = "CVSS", Value = finding.CvssScore?.ToString("F1") ?? "N/A" },
                        new SlackField { Title = "CVE", Value = finding.VulnerabilityId ?? "N/A" },
                        new SlackField { Title = "Endpoint", Value = finding.Endpoint ?? "N/A" }
                    }
                }
            }
        };

        await SendSlackAsync(slackNotification, cancellationToken);

        // Email notification
        var emailNotification = new EmailNotification
        {
            To = new List<string> { asset.OwnerEmail },
            Subject = $"[CRITICAL] Security Vulnerability Detected - {asset.Hostname}",
            Body = BuildCriticalFindingEmailBody(finding, asset)
        };

        await SendEmailAsync(emailNotification, cancellationToken);

        _logger.LogInformation(
            "Critical finding notification sent: {Title} on {Asset}",
            finding.Title, asset.Hostname);
    }

    private static string GetDuration(ScanRun scan)
    {
        if (scan.StartedAt == null || scan.CompletedAt == null)
            return "N/A";

        var duration = scan.CompletedAt.Value - scan.StartedAt.Value;
        return duration.TotalHours >= 1
            ? $"{duration.TotalHours:F1} hours"
            : $"{duration.TotalMinutes:F0} minutes";
    }

    private static string BuildCriticalFindingEmailBody(Finding finding, Asset asset)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .header {{ background: #dc3545; color: white; padding: 20px; text-align: center; }}
        .content {{ padding: 20px; }}
        .field {{ margin-bottom: 15px; }}
        .label {{ font-weight: bold; color: #666; }}
        .value {{ margin-left: 10px; }}
        .critical {{ color: #dc3545; font-weight: bold; }}
        .action {{ background: #f8f9fa; padding: 15px; margin-top: 20px; border-left: 4px solid #dc3545; }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>⚠️ Critical Security Vulnerability Detected</h1>
    </div>
    <div class='content'>
        <div class='field'>
            <span class='label'>Asset:</span>
            <span class='value'>{asset.Hostname}</span>
        </div>
        <div class='field'>
            <span class='label'>Vulnerability:</span>
            <span class='value critical'>{finding.Title}</span>
        </div>
        <div class='field'>
            <span class='label'>CVSS Score:</span>
            <span class='value'>{finding.CvssScore?.ToString("F1") ?? "N/A"}</span>
        </div>
        <div class='field'>
            <span class='label'>CVE ID:</span>
            <span class='value'>{finding.VulnerabilityId ?? "N/A"}</span>
        </div>
        <div class='field'>
            <span class='label'>Endpoint:</span>
            <span class='value'>{finding.Endpoint ?? "N/A"}</span>
        </div>
        <div class='field'>
            <span class='label'>Description:</span>
            <p>{finding.Description ?? "No description available"}</p>
        </div>
        <div class='action'>
            <strong>Recommended Action:</strong>
            <p>{finding.RemediationHint ?? "Please investigate and remediate this vulnerability immediately."}</p>
        </div>
    </div>
</body>
</html>";
    }
}
