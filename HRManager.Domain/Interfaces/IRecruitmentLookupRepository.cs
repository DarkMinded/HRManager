using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public interface IRecruitmentLookupRepository
{
    Task<JobRequestStatus?> GetJobRequestStatusAsync(
        string name,
        CancellationToken cancellationToken = default);
    Task<PositionApplicationStatus?> GetPositionApplicationStatusAsync(
        string name,
        CancellationToken cancellationToken = default);
}
