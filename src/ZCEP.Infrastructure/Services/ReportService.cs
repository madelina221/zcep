using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ZCEP.Domain.Entities;
using ZCEP.Domain.Enums;
using ZCEP.Infrastructure.Data;

namespace ZCEP.Infrastructure.Services;

/// <summary>
/// Interface for report generation service
/// </summary>
public interface IReportService
{
    Task<byte[]> GenerateScanReportAsync(Guid scanRunId, CancellationToken cancellationToken = default);
    Task<byte[]> GenerateAssetReportAsync(Guid assetId, CancellationToken cancellationToken = default);
    Task<byte[]> GenerateExecutiveSummaryAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// PDF report generation service using QuestPDF
/// </summary>
public class ReportService : IReportService
{
    private readonly ZCepDbContext _context;
    private readonly ILogger<ReportService> _logger;

    public ReportService(ZCepDbContext context, ILogger<ReportService> logger)
    {
        _context = context;
        _logger = logger;

        // Configure QuestPDF license (Community license for non-commercial)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GenerateScanReportAsync(Guid scanRunId, CancellationToken cancellationToken = default)
    {
        var scanRun = await _context.ScanRuns
            .Include(s => s.Targets)
                .ThenInclude(t => t.Asset)
            .Include(s => s.Findings.Where(f => f.IsActive))
            .Include(s => s.Findings.Where(f => f.IsActive))
            .FirstOrDefaultAsync(s => s.Id == scanRunId, cancellationToken)
            ?? throw new KeyNotFoundException($"Scan run {scanRunId} not found");

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                // Header
                page.Header().Element(c => ComposeHeader(c, "Scan Report"));

                // Content
                page.Content().Element(c => ComposeScanReportContent(c, scanRun));

                // Footer
                page.Footer().Element(ComposeFooter);
            });
        });

        _logger.LogInformation("Generated scan report for {ScanRunId}", scanRunId);

        try 
        {
            return document.GeneratePdf();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PDF Generation Failed for ScanRun {ScanRunId}", scanRunId);
            throw;
        }
    }

    public async Task<byte[]> GenerateAssetReportAsync(Guid assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _context.Assets
            .Include(a => a.Findings.Where(f => f.IsActive))
            .Include(a => a.ScanTargets)
                .ThenInclude(t => t.ScanRun)
            .FirstOrDefaultAsync(a => a.Id == assetId && a.IsActive, cancellationToken)
            ?? throw new KeyNotFoundException($"Asset {assetId} not found");

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Element(c => ComposeHeader(c, "Asset Security Report"));
                page.Content().Element(c => ComposeAssetReportContent(c, asset));
                page.Footer().Element(ComposeFooter);
            });
        });

        _logger.LogInformation("Generated asset report for {AssetId}", assetId);

        return document.GeneratePdf();
    }

    public async Task<byte[]> GenerateExecutiveSummaryAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
    {
        var from = fromDate ?? DateTime.UtcNow.AddDays(-30);
        var to = toDate ?? DateTime.UtcNow;

        var scanRuns = await _context.ScanRuns
            .Where(s => s.CreatedAt >= from && s.CreatedAt <= to)
            .ToListAsync(cancellationToken);

        var findings = await _context.Findings
            .Where(f => f.IsActive && f.CreatedAt >= from && f.CreatedAt <= to)
            .ToListAsync(cancellationToken);

        var assets = await _context.Assets
            .Where(a => a.IsActive)
            .ToListAsync(cancellationToken);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Element(c => ComposeHeader(c, "Executive Security Summary"));
                page.Content().Element(c => ComposeExecutiveSummaryContent(c, from, to, scanRuns, findings, assets));
                page.Footer().Element(ComposeFooter);
            });
        });

        _logger.LogInformation("Generated executive summary for {From} to {To}", from, to);
        
        try
        {
            return document.GeneratePdf();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PDF Generation Failed for Executive Summary");
            throw;
        }
    }

    // Compose methods

    private static void ComposeHeader(IContainer container, string title)
    {
        container
            .PaddingBottom(10)
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten1)
            .Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Z-CEP Security Platform").Bold().FontSize(14).FontColor(Colors.Blue.Darken2);
                    column.Item().Text(title).FontSize(18).Bold();
                });

                row.ConstantItem(100).AlignRight().Column(column =>
                {
                    column.Item().Text(DateTime.UtcNow.ToString("yyyy-MM-dd")).FontSize(10);
                    column.Item().Text("Confidential").FontSize(8).FontColor(Colors.Red.Medium);
                });
            });
    }

    private static void ComposeFooter(IContainer container)
    {
        container.BorderTop(1).BorderColor(Colors.Grey.Lighten1).PaddingTop(5).Row(row =>
        {
            row.RelativeItem().Text(text =>
            {
                text.Span("Z-CEP Security Platform • Generated: ").FontSize(8);
                text.Span(DateTime.UtcNow.ToString("u")).FontSize(8);
            });
            row.ConstantItem(50).AlignRight().Text(text =>
            {
                text.Span("Page ").FontSize(8);
                text.CurrentPageNumber().FontSize(8);
            });
        });
    }

    private static void ComposeScanReportContent(IContainer container, ScanRun scanRun)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // Scan Summary
            column.Item().Text("Scan Summary").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(120);
                    c.RelativeColumn();
                });

                table.Cell().Text("Scan Name:").Bold();
                table.Cell().Text(scanRun.ScanName);

                table.Cell().Text("Scanner:").Bold();
                table.Cell().Text(scanRun.ScannerType.ToString());

                table.Cell().Text("Status:").Bold();
                table.Cell().Text(scanRun.Status.ToString());

                table.Cell().Text("Started:").Bold();
                table.Cell().Text(scanRun.StartedAt?.ToString("u") ?? "N/A");

                table.Cell().Text("Completed:").Bold();
                table.Cell().Text(scanRun.CompletedAt?.ToString("u") ?? "N/A");

                table.Cell().Text("Total Findings:").Bold();
                table.Cell().Text(scanRun.FindingCount.ToString());
            });

            // Severity Breakdown
            column.Item().PaddingTop(15).Text("Findings by Severity").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Row(row =>
            {
                var findings = scanRun.Findings.ToList();
                var critical = findings.Count(f => f.Severity == FindingSeverity.Critical);
                var high = findings.Count(f => f.Severity == FindingSeverity.High);
                var medium = findings.Count(f => f.Severity == FindingSeverity.Medium);
                var low = findings.Count(f => f.Severity == FindingSeverity.Low);

                row.RelativeItem().Background(Colors.Red.Darken1).Padding(10).Column(c =>
                {
                    c.Item().Text("Critical").FontColor(Colors.White).Bold();
                    c.Item().Text(critical.ToString()).FontColor(Colors.White).FontSize(20);
                });
                row.RelativeItem().Background(Colors.Orange.Medium).Padding(10).Column(c =>
                {
                    c.Item().Text("High").FontColor(Colors.White).Bold();
                    c.Item().Text(high.ToString()).FontColor(Colors.White).FontSize(20);
                });
                row.RelativeItem().Background(Colors.Yellow.Darken2).Padding(10).Column(c =>
                {
                    c.Item().Text("Medium").FontColor(Colors.White).Bold();
                    c.Item().Text(medium.ToString()).FontColor(Colors.White).FontSize(20);
                });
                row.RelativeItem().Background(Colors.Green.Medium).Padding(10).Column(c =>
                {
                    c.Item().Text("Low").FontColor(Colors.White).Bold();
                    c.Item().Text(low.ToString()).FontColor(Colors.White).FontSize(20);
                });
            });

            // Finding Details
            column.Item().PaddingTop(15).Text("Finding Details").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.ConstantColumn(60);
                    c.ConstantColumn(50);
                    c.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Title").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Severity").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("CVSS").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Status").Bold();
                });

                foreach (var finding in scanRun.Findings.OrderByDescending(f => f.Severity).Take(20))
                {
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                        .Text(finding.Title).FontSize(9);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                        .Text(finding.Severity.ToString()).FontSize(9)
                        .FontColor(GetSeverityColor(finding.Severity));
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                        .Text(finding.CvssScore?.ToString("F1") ?? "-").FontSize(9);
                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                        .Text(finding.Status.ToString()).FontSize(9);
                }
            });

            if (scanRun.Findings.Count > 20)
            {
                column.Item().Text($"... and {scanRun.Findings.Count - 20} more findings").FontSize(9).Italic();
            }
        });
    }

    private static void ComposeAssetReportContent(IContainer container, Asset asset)
    {
        container.PaddingVertical(10).Column(column =>
        {
            // Asset Info
            column.Item().Text("Asset Information").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(120);
                    c.RelativeColumn();
                });

                table.Cell().Text("Hostname:").Bold();
                table.Cell().Text(asset.Hostname);

                table.Cell().Text("IP Address:").Bold();
                table.Cell().Text(asset.IpAddress?.ToString() ?? "N/A");

                table.Cell().Text("Type:").Bold();
                table.Cell().Text(asset.AssetType.ToString());

                table.Cell().Text("Environment:").Bold();
                table.Cell().Text(asset.Environment.ToString());

                table.Cell().Text("Criticality:").Bold();
                table.Cell().Text(asset.Criticality.ToString());

                table.Cell().Text("Owner:").Bold();
                table.Cell().Text(asset.OwnerEmail);
            });

            // Findings Summary
            var findings = asset.Findings.ToList();
            column.Item().PaddingTop(15).Text($"Active Findings ({findings.Count})").Bold().FontSize(14);

            if (findings.Any())
            {
                column.Item().PaddingVertical(5).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.RelativeColumn(3);
                        c.ConstantColumn(60);
                        c.ConstantColumn(50);
                        c.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Title").Bold();
                        header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Severity").Bold();
                        header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("CVSS").Bold();
                        header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("First Seen").Bold();
                    });

                    foreach (var finding in findings.OrderByDescending(f => f.Severity))
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                            .Text(finding.Title).FontSize(9);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                            .Text(finding.Severity.ToString()).FontSize(9)
                            .FontColor(GetSeverityColor(finding.Severity));
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                            .Text(finding.CvssScore?.ToString("F1") ?? "-").FontSize(9);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(3)
                            .Text(finding.FirstSeenAt.ToString("yyyy-MM-dd")).FontSize(9);
                    }
                });
            }
            else
            {
                column.Item().Text("No active findings").Italic();
            }
        });
    }

    private static void ComposeExecutiveSummaryContent(IContainer container, DateTime from, DateTime to,
        List<ScanRun> scanRuns, List<Finding> findings, List<Asset> assets)
    {
        container.PaddingVertical(10).Column(column =>
        {
            column.Item().Text($"Report Period: {from:yyyy-MM-dd} to {to:yyyy-MM-dd}").FontSize(11);

            // Key Metrics
            column.Item().PaddingTop(15).Text("Key Metrics").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Row(row =>
            {
                row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(15).Column(c =>
                {
                    c.Item().Text("Total Assets").Bold();
                    c.Item().Text(assets.Count.ToString()).FontSize(24);
                });
                row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(15).Column(c =>
                {
                    c.Item().Text("Scans Executed").Bold();
                    c.Item().Text(scanRuns.Count.ToString()).FontSize(24);
                });
                row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten1).Padding(15).Column(c =>
                {
                    c.Item().Text("New Findings").Bold();
                    c.Item().Text(findings.Count.ToString()).FontSize(24);
                });
            });

            // Risk Summary
            column.Item().PaddingTop(15).Text("Risk Distribution").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Row(row =>
            {
                var critical = findings.Count(f => f.Severity == FindingSeverity.Critical);
                var high = findings.Count(f => f.Severity == FindingSeverity.High);
                var medium = findings.Count(f => f.Severity == FindingSeverity.Medium);
                var low = findings.Count(f => f.Severity == FindingSeverity.Low);

                row.RelativeItem().Background(Colors.Red.Darken1).Padding(10).Column(c =>
                {
                    c.Item().Text("Critical").FontColor(Colors.White).Bold();
                    c.Item().Text(critical.ToString()).FontColor(Colors.White).FontSize(20);
                });
                row.RelativeItem().Background(Colors.Orange.Medium).Padding(10).Column(c =>
                {
                    c.Item().Text("High").FontColor(Colors.White).Bold();
                    c.Item().Text(high.ToString()).FontColor(Colors.White).FontSize(20);
                });
                row.RelativeItem().Background(Colors.Yellow.Darken2).Padding(10).Column(c =>
                {
                    c.Item().Text("Medium").FontColor(Colors.White).Bold();
                    c.Item().Text(medium.ToString()).FontColor(Colors.White).FontSize(20);
                });
                row.RelativeItem().Background(Colors.Green.Medium).Padding(10).Column(c =>
                {
                    c.Item().Text("Low").FontColor(Colors.White).Bold();
                    c.Item().Text(low.ToString()).FontColor(Colors.White).FontSize(20);
                });
            });

            // Scanner Activity
            column.Item().PaddingTop(15).Text("Scanner Activity").Bold().FontSize(14);
            column.Item().PaddingVertical(5).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn();
                    c.ConstantColumn(80);
                    c.ConstantColumn(80);
                });

                table.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Scanner").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Scans").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Findings").Bold();
                });

                foreach (var group in scanRuns.GroupBy(s => s.ScannerType))
                {
                    table.Cell().Padding(5).Text(group.Key.ToString());
                    table.Cell().Padding(5).Text(group.Count().ToString());
                    table.Cell().Padding(5).Text(group.Sum(s => s.FindingCount).ToString());
                }
            });

            // Top Risky Assets
            column.Item().PaddingTop(15).Text("Top 5 Risky Assets").Bold().FontSize(14);
            var topRiskyAssets = assets
                .Select(a => new { Asset = a, FindingCount = findings.Count(f => f.AssetId == a.Id) })
                .OrderByDescending(x => x.FindingCount)
                .Take(5);

            column.Item().PaddingVertical(5).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(2);
                    c.RelativeColumn();
                    c.ConstantColumn(60);
                    c.ConstantColumn(60);
                });

                table.Header(header =>
                {
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Asset").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Environment").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Criticality").Bold();
                    header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Findings").Bold();
                });

                foreach (var item in topRiskyAssets)
                {
                    table.Cell().Padding(3).Text(item.Asset.Hostname).FontSize(9);
                    table.Cell().Padding(3).Text(item.Asset.Environment.ToString()).FontSize(9);
                    table.Cell().Padding(3).Text(item.Asset.Criticality.ToString()).FontSize(9);
                    table.Cell().Padding(3).Text(item.FindingCount.ToString()).FontSize(9);
                }
            });
        });
    }

    private static Color GetSeverityColor(FindingSeverity severity)
    {
        return severity switch
        {
            FindingSeverity.Critical => Colors.Red.Darken1,
            FindingSeverity.High => Colors.Orange.Medium,
            FindingSeverity.Medium => Colors.Yellow.Darken3,
            FindingSeverity.Low => Colors.Green.Medium,
            _ => Colors.Grey.Medium
        };
    }
}
