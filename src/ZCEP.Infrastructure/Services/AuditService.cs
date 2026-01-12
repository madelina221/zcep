using System.Text.Json;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly ZCepDbContext _context;

    public AuditService(ZCepDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(
        string action, 
        string entityType, 
        Guid? entityId, 
        object? oldValues, 
        object? newValues,
        Guid? userId, 
        string? ipAddress, 
        string? userAgent, 
        string? requestId,
        CancellationToken cancellationToken = default)
    {
        var auditLog = new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues != null 
                ? JsonDocument.Parse(JsonSerializer.Serialize(oldValues)) 
                : null,
            NewValues = newValues != null 
                ? JsonDocument.Parse(JsonSerializer.Serialize(newValues)) 
                : null,
            UserId = userId,
            IpAddress = !string.IsNullOrEmpty(ipAddress) 
                ? System.Net.IPAddress.Parse(ipAddress) 
                : null,
            UserAgent = userAgent,
            RequestId = requestId
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
