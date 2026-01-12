using ZCEP.Domain.Entities;

namespace ZCEP.Application.Interfaces;

public interface ISonarQubeService
{
    Task TriggerScanAsync(Asset asset, ScanRun scanRun, CancellationToken cancellationToken = default);
    Task<List<Finding>> GetScanResultsAsync(string projectKey, Guid scanRunId, Guid assetId, Guid tenantId, CancellationToken cancellationToken = default);
}
