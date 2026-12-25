using HRManager.Application.Common;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class RecordingRecruitmentLookupRepository : IRecruitmentLookupRepository
{
    public List<JobRequestStatus> JobRequestStatuses { get; } =
        JobRequestStatusCatalog.All.Select(name => new JobRequestStatus(name)).ToList();

    public List<PositionApplicationStatus> ApplicationStatuses { get; } =
        ApplicationStatusCatalog.All.Select(name => new PositionApplicationStatus(name)).ToList();

    public Task<JobRequestStatus?> GetJobRequestStatusAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(JobRequestStatuses.FirstOrDefault(status => status.Name == name));

    public Task<PositionApplicationStatus?> GetPositionApplicationStatusAsync(
        string name,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(ApplicationStatuses.FirstOrDefault(status => status.Name == name));
}

internal sealed class RecordingJobRequestRepository : IJobRequestRepository
{
    public List<JobRequest> Items { get; } = [];
    public int UpdateCalls { get; private set; }

    public Task<JobRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(request => request.Id == id && !request.IsDeleted));

    public Task<JobRequest?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<JobRequest>> GetAllReadOnlyAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<JobRequest> items = Items
            .Where(request => !request.IsDeleted)
            .OrderByDescending(request => request.CreatedAtUtc)
            .ToList();
        return Task.FromResult(items);
    }

    public Task AddAsync(JobRequest jobRequest, CancellationToken cancellationToken = default)
    {
        Items.Add(jobRequest);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(JobRequest jobRequest, CancellationToken cancellationToken = default)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }
}

internal sealed class RecordingPositionApplicationRepository : IPositionApplicationRepository
{
    public List<PositionApplication> Items { get; } = [];
    public Func<Guid, string> PositionNameResolver { get; set; } = _ => string.Empty;
    public int UpdateCalls { get; private set; }

    public Task<PositionApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(application => application.Id == id && !application.IsDeleted));

    public Task<PositionApplication?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<PositionApplicationWithPosition>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PositionApplicationWithPosition> items = Items
            .Where(application => !application.IsDeleted)
            .OrderByDescending(application => application.CreatedAtUtc)
            .Select(application => new PositionApplicationWithPosition(
                application,
                PositionNameResolver(application.PositionId)))
            .ToList();
        return Task.FromResult(items);
    }

    public Task AddAsync(PositionApplication application, CancellationToken cancellationToken = default)
    {
        Items.Add(application);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(PositionApplication application, CancellationToken cancellationToken = default)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }
}
