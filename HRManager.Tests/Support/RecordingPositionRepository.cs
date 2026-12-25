using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class RecordingPositionRepository : IPositionRepository
{
    public List<Position> Items { get; } = [];
    public List<PositionQuestion> Questions { get; } = [];

    public Task<Position?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(position => position.Id == id && !position.IsDeleted));

    public Task<Position?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(position => position.Id == id && !position.IsDeleted));

    public Task<Position?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(position => position.Id == id));

    public Task<IReadOnlyList<Position>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Position> active = Items
            .Where(position => !position.IsDeleted)
            .OrderBy(position => position.HierarchicalLevel)
            .ThenBy(position => position.Name)
            .ToList();
        return Task.FromResult(active);
    }

    public Task<IReadOnlyList<Position>> GetDeletedAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Position> deleted = Items
            .Where(position => position.IsDeleted)
            .OrderBy(position => position.HierarchicalLevel)
            .ThenBy(position => position.Name)
            .ToList();
        return Task.FromResult(deleted);
    }

    public Task<IReadOnlyList<PositionQuestion>> GetQuestionsAsync(
        Guid positionId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PositionQuestion> items = Questions
            .Where(question => question.PositionId == positionId && !question.IsDeleted)
            .OrderBy(question => question.DisplayOrder)
            .ToList();
        return Task.FromResult(items);
    }

    public Task ReplaceQuestionsAsync(
        Guid positionId,
        IReadOnlyList<PositionQuestion> questions,
        CancellationToken cancellationToken = default)
    {
        foreach (var existing in Questions.Where(question => question.PositionId == positionId && !question.IsDeleted))
            existing.SoftDelete(DateTime.UtcNow);
        Questions.AddRange(questions);
        return Task.CompletedTask;
    }

    public Task AddAsync(Position position, CancellationToken cancellationToken = default)
    {
        Items.Add(position);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Position position, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var position = Items.FirstOrDefault(item => item.Id == id && !item.IsDeleted);
        position?.SoftDelete(DateTime.UtcNow);
        return Task.CompletedTask;
    }
}
