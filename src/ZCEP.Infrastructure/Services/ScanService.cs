using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.DTOs;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public class ScanService : IScanService
{
    private readonly ZCepDbContext _context;

    public ScanService(ZCepDbContext context)
    {
        _context = context;
    }

    public async Task<ScanRunDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var scanRun = await _context.ScanRuns
            .Include(s => s.ScanProfile)
            .Include(s => s.Findings)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        return scanRun == null ? null : MapToDto(scanRun);
    }

    public async Task<PagedResult<ScanRunDto>> GetAllAsync(ScanFilterParams filter, CancellationToken cancellationToken = default)
    {
        var query = _context.ScanRuns
            .Include(s => s.ScanProfile)
            .AsNoTracking()
            .AsQueryable();

        // Apply filters
        if (filter.ScannerType.HasValue)
            query = query.Where(s => s.ScannerType == filter.ScannerType.Value);

        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);

        if (filter.FromDate.HasValue)
            query = query.Where(s => s.CreatedAt >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(s => s.CreatedAt <= filter.ToDate.Value);

        // Count total
        var totalItems = await query.CountAsync(cancellationToken);

        // Apply pagination
        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ScanRunDto>
        {
            Items = items.Select(MapToDto).ToList(),
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalItems = totalItems
        };
    }

    public Task<ScanRunDto> CreateAsync(CreateScanRunDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Use specific scanner service methods for creation");
    }

    public Task CancelAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        // TODO: Implement cancellation logic distributed to specific services
        throw new NotImplementedException();
    }

    private static ScanRunDto MapToDto(ScanRun entity)
    {
        return new ScanRunDto
        {
            Id = entity.Id,
            ScanName = entity.ScanName,
            ScannerType = entity.ScannerType,
            TriggerType = entity.TriggerType,
            Status = entity.Status,
            StartedAt = entity.StartedAt,
            CompletedAt = entity.CompletedAt,
            TargetCount = entity.TargetCount,
            FindingCount = entity.FindingCount,
            NewFindingCount = entity.NewFindingCount,
            ErrorMessage = entity.ErrorMessage,
            CreatedAt = entity.CreatedAt
        };
    }
}
