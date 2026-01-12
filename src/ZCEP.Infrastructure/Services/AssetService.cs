using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ZCEP.Application.DTOs;
using ZCEP.Application.Interfaces;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

public class AssetService : IAssetService
{
    private readonly ZCepDbContext _context;
    private readonly IAuditService _auditService;

    public AssetService(ZCepDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<AssetDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets
            .Include(a => a.ScanProfile)
            .Include(a => a.Findings.Where(f => f.IsActive && f.Status != FindingStatus.Fixed && f.Status != FindingStatus.Verified))
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        return asset == null ? null : MapToDto(asset);
    }

    public async Task<PagedResult<AssetDto>> GetAllAsync(AssetFilterParams filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Assets
            .Include(a => a.ScanProfile)
            .AsQueryable();

        // Apply filters
        if (filter.Environment.HasValue)
            query = query.Where(a => a.Environment == filter.Environment.Value);

        if (filter.Criticality.HasValue)
            query = query.Where(a => a.Criticality == filter.Criticality.Value);

        if (filter.AssetType.HasValue)
            query = query.Where(a => a.AssetType == filter.AssetType.Value);

        if (!string.IsNullOrEmpty(filter.OwnerEmail))
            query = query.Where(a => a.OwnerEmail == filter.OwnerEmail);

        if (filter.IsActive.HasValue)
            query = query.Where(a => a.IsActive == filter.IsActive.Value);

        if (!string.IsNullOrEmpty(filter.Search))
        {
            var search = filter.Search.ToLower();
            query = query.Where(a => 
                a.Hostname.ToLower().Contains(search) ||
                (a.IpAddress != null && a.IpAddress.ToString().Contains(search)));
        }

        // Count total
        var totalItems = await query.CountAsync(cancellationToken);

        // Apply pagination
        var assets = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AssetDto>
        {
            Items = assets.Select(MapToDto).ToList(),
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalItems = totalItems
        };
    }

    public async Task<AssetDto> CreateAsync(CreateAssetDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        var hostname = !string.IsNullOrWhiteSpace(dto.Hostname) ? dto.Hostname : dto.IpAddress;
        
        if (string.IsNullOrWhiteSpace(hostname))
        {
            throw new ArgumentException("Either Hostname or IP Address must be provided.");
        }

        var asset = new Asset
        {
            Hostname = hostname,
            IpAddress = !string.IsNullOrEmpty(dto.IpAddress) ? IPAddress.Parse(dto.IpAddress) : null,
            AssetType = dto.AssetType,
            Environment = dto.Environment,
            OwnerUnit = dto.OwnerUnit ?? "Unknown",
            OwnerTeam = dto.OwnerTeam,
            OwnerEmail = dto.OwnerEmail ?? "unknown@company.com",
            Criticality = dto.Criticality,
            InternetExposed = dto.InternetExposed,
            AuthRequired = dto.AuthRequired,
            TechnologyStack = dto.TechnologyStack != null 
                ? JsonDocument.Parse(JsonSerializer.Serialize(dto.TechnologyStack)) 
                : null,
            ScanProfileId = dto.ScanProfileId,
            CmdbSyncId = dto.CmdbSyncId,
            CreatedById = userId != Guid.Empty ? userId : null
        };

        _context.Assets.Add(asset);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "asset.created",
            "Asset",
            asset.Id,
            null,
            new { asset.Hostname, asset.Environment, asset.Criticality },
            userId != Guid.Empty ? userId : null,
            null, null, null,
            cancellationToken);

        return MapToDto(asset);
    }

    public async Task<AssetDto> UpdateAsync(Guid id, UpdateAssetDto dto, Guid userId, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {id} not found");

        var oldValues = new
        {
            asset.Hostname,
            asset.Environment,
            asset.Criticality,
            asset.OwnerEmail
        };

        // Apply updates
        if (dto.Hostname != null) asset.Hostname = dto.Hostname;
        if (dto.IpAddress != null) asset.IpAddress = IPAddress.Parse(dto.IpAddress);
        if (dto.AssetType.HasValue) asset.AssetType = dto.AssetType.Value;
        if (dto.Environment.HasValue) asset.Environment = dto.Environment.Value;
        if (dto.OwnerUnit != null) asset.OwnerUnit = dto.OwnerUnit;
        if (dto.OwnerTeam != null) asset.OwnerTeam = dto.OwnerTeam;
        if (dto.OwnerEmail != null) asset.OwnerEmail = dto.OwnerEmail;
        if (dto.Criticality.HasValue) asset.Criticality = dto.Criticality.Value;
        if (dto.InternetExposed.HasValue) asset.InternetExposed = dto.InternetExposed.Value;
        if (dto.AuthRequired.HasValue) asset.AuthRequired = dto.AuthRequired.Value;
        if (dto.TechnologyStack != null)
            asset.TechnologyStack = JsonDocument.Parse(JsonSerializer.Serialize(dto.TechnologyStack));
        if (dto.ScanProfileId.HasValue) asset.ScanProfileId = dto.ScanProfileId;

        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "asset.updated",
            "Asset",
            asset.Id,
            oldValues,
            new { asset.Hostname, asset.Environment, asset.Criticality, asset.OwnerEmail },
            userId != Guid.Empty ? userId : null,
            null, null, null,
            cancellationToken);

        return MapToDto(asset);
    }

    public async Task DeleteAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {id} not found");

        asset.IsActive = false;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditService.LogAsync(
            "asset.deleted",
            "Asset",
            asset.Id,
            new { asset.Hostname },
            null,
            userId != Guid.Empty ? userId : null,
            null, null, null,
            cancellationToken);
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Assets.AnyAsync(a => a.Id == id && a.IsActive, cancellationToken);
    }

    private static AssetDto MapToDto(Asset asset)
    {
        var findings = asset.Findings?.ToList() ?? new List<Finding>();
        
        return new AssetDto
        {
            Id = asset.Id,
            Hostname = asset.Hostname,
            IpAddress = asset.IpAddress?.ToString(),
            AssetType = asset.AssetType,
            Environment = asset.Environment,
            OwnerUnit = asset.OwnerUnit,
            OwnerTeam = asset.OwnerTeam,
            OwnerEmail = asset.OwnerEmail,
            Criticality = asset.Criticality,
            InternetExposed = asset.InternetExposed,
            AuthRequired = asset.AuthRequired,
            ScanProfileId = asset.ScanProfileId,
            ScanProfileName = asset.ScanProfile?.Name,
            LastScanDate = asset.LastScanDate,
            IsActive = asset.IsActive,
            CreatedAt = asset.CreatedAt,
            FindingSummary = new FindingSummaryDto
            {
                Critical = findings.Count(f => f.Severity == FindingSeverity.Critical),
                High = findings.Count(f => f.Severity == FindingSeverity.High),
                Medium = findings.Count(f => f.Severity == FindingSeverity.Medium),
                Low = findings.Count(f => f.Severity == FindingSeverity.Low)
            }
        };
    }
}
