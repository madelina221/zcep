using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ZCEP.Domain.Entities;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public interface ISettingsService
{
    Task<T> GetValueAsync<T>(string category, string key, T defaultValue, CancellationToken cancellationToken = default);
    Task SetValueAsync<T>(string category, string key, T value, string userId, CancellationToken cancellationToken = default);
    Task<Dictionary<string, object>> GetCategoryAsync(string category, CancellationToken cancellationToken = default);
}

public class SettingsService : ISettingsService
{
    private readonly ZCepDbContext _context;
    private readonly IMemoryCache _cache;
    private const int CacheDurationMinutes = 5;

    public SettingsService(ZCepDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<T> GetValueAsync<T>(string category, string key, T defaultValue, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"settings:{category}:{key}";
        
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CacheDurationMinutes);
            
            var setting = await _context.Settings
                .FirstOrDefaultAsync(s => s.Category == category && s.Key == key, cancellationToken);

            if (setting == null) return defaultValue;

            try
            {
                return (T)Convert.ChangeType(setting.Value, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }) ?? defaultValue;
    }

    public async Task SetValueAsync<T>(string category, string key, T value, string userId, CancellationToken cancellationToken = default)
    {
        var setting = await _context.Settings
            .FirstOrDefaultAsync(s => s.Category == category && s.Key == key, cancellationToken);

        var stringValue = value?.ToString() ?? "";

        if (setting == null)
        {
            setting = new Settings
            {
                Category = category,
                Key = key,
                Value = stringValue
                // CreatedBy = userId, // Property missing in Entity
                // CreatedAt = DateTime.UtcNow // Property missing in Entity
            };
            _context.Settings.Add(setting);
        }
        else
        {
            setting.Value = stringValue;
            setting.UpdatedBy = userId;
            setting.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        
        // Invalidate cache
        var cacheKey = $"settings:{category}:{key}";
        _cache.Remove(cacheKey);
    }

    public async Task<Dictionary<string, object>> GetCategoryAsync(string category, CancellationToken cancellationToken = default)
    {
        var settings = await _context.Settings
            .Where(s => s.Category == category)
            .ToDictionaryAsync(s => s.Key, s => (object)s.Value, cancellationToken);
            
        return settings;
    }
}
