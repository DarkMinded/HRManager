using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public interface IJobRequestRepository
{
    Task<JobRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<JobRequest?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobRequest>> GetAllReadOnlyAsync(CancellationToken cancellationToken = default);
    Task AddAsync(JobRequest jobRequest, CancellationToken cancellationToken = default);
    Task UpdateAsync(JobRequest jobRequest, CancellationToken cancellationToken = default);
}
