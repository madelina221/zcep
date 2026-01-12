using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZCEP.Application.DTOs;
using ZCEP.Infrastructure.Services;

namespace ZCEP.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize(Policy = "OperatorOrAdmin")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        INotificationService notificationService,
        ILogger<NotificationsController> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Send a test email notification
    /// </summary>
    [HttpPost("test/email")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> TestEmail([FromBody] TestEmailRequest request, CancellationToken cancellationToken)
    {
        var notification = new EmailNotification
        {
            To = new List<string> { request.To },
            Subject = "[Z-CEP] Test Notification",
            Body = "<h2>Test Email</h2><p>This is a test notification from Z-CEP Security Platform.</p>"
        };

        await _notificationService.SendEmailAsync(notification, cancellationToken);

        return Ok(new ApiResponse<object>
        {
            Data = new { Message = "Test email sent" },
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Send a test Slack notification
    /// </summary>
    [HttpPost("test/slack")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> TestSlack([FromBody] TestSlackRequest? request, CancellationToken cancellationToken)
    {
        var notification = new SlackNotification
        {
            Channel = request?.Channel,
            Text = ":white_check_mark: Z-CEP Test Notification",
            Attachments = new List<SlackAttachment>
            {
                new SlackAttachment
                {
                    Color = "#28a745",
                    Title = "Test Message",
                    Text = "This is a test notification from Z-CEP Security Platform.",
                    Fields = new List<SlackField>
                    {
                        new SlackField { Title = "Status", Value = "Connected" },
                        new SlackField { Title = "Time", Value = DateTime.UtcNow.ToString("u") }
                    }
                }
            }
        };

        await _notificationService.SendSlackAsync(notification, cancellationToken);

        return Ok(new ApiResponse<object>
        {
            Data = new { Message = "Test Slack notification sent" },
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Send custom email notification
    /// </summary>
    [HttpPost("email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendEmail([FromBody] SendEmailRequest request, CancellationToken cancellationToken)
    {
        var notification = new EmailNotification
        {
            To = request.To,
            Cc = request.Cc ?? new List<string>(),
            Subject = request.Subject,
            Body = request.Body,
            IsHtml = request.IsHtml
        };

        await _notificationService.SendEmailAsync(notification, cancellationToken);

        return Ok(new ApiResponse<object>
        {
            Data = new { Message = $"Email sent to {request.To.Count} recipients" },
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }

    /// <summary>
    /// Send custom Slack notification
    /// </summary>
    [HttpPost("slack")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SendSlack([FromBody] SendSlackRequest request, CancellationToken cancellationToken)
    {
        var notification = new SlackNotification
        {
            Channel = request.Channel,
            Text = request.Text,
            IconEmoji = request.IconEmoji
        };

        await _notificationService.SendSlackAsync(notification, cancellationToken);

        return Ok(new ApiResponse<object>
        {
            Data = new { Message = "Slack notification sent" },
            Meta = new ApiMeta { RequestId = HttpContext.TraceIdentifier }
        });
    }
}

public record TestEmailRequest
{
    public string To { get; init; } = "";
}

public record TestSlackRequest
{
    public string? Channel { get; init; }
}

public record SendEmailRequest
{
    public List<string> To { get; init; } = new();
    public List<string>? Cc { get; init; }
    public string Subject { get; init; } = "";
    public string Body { get; init; } = "";
    public bool IsHtml { get; init; } = true;
}

public record SendSlackRequest
{
    public string? Channel { get; init; }
    public string Text { get; init; } = "";
    public string? IconEmoji { get; init; }
}
