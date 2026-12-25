using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public sealed record PositionApplicationWithPosition(
    PositionApplication Application,
    string PositionName);

public interface IPositionApplicationRepository
{
    Task<PositionApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PositionApplication?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PositionApplicationWithPosition>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken = default);
    Task AddAsync(PositionApplication application, CancellationToken cancellationToken = default);
    Task UpdateAsync(PositionApplication application, CancellationToken cancellationToken = default);
}
