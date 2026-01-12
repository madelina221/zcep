using ZCEP.Domain.Entities;

namespace ZCEP.Application.Interfaces;

public interface ISemgrepService
{
    Task<List<Finding>> ScanRepositoryAsync(string repositoryPath, Guid scanRunId, Guid assetId, Guid tenantId, CancellationToken cancellationToken = default);
}
