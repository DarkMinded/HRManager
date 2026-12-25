using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public interface IPositionRepository
{
    Task<Position?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Position?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Position?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Position>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Position>> GetDeletedAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PositionQuestion>> GetQuestionsAsync(Guid positionId, CancellationToken cancellationToken = default);
    Task ReplaceQuestionsAsync(
        Guid positionId,
        IReadOnlyList<PositionQuestion> questions,
        CancellationToken cancellationToken = default);
    Task AddAsync(Position position, CancellationToken cancellationToken = default);
    Task UpdateAsync(Position position, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
