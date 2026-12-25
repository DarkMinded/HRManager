using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public class PositionRepository : IPositionRepository
{
    private readonly AppDbContext _context;

    public PositionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Position?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Positions
            .FirstOrDefaultAsync(position => position.Id == id, cancellationToken);
    }

    public async Task<Position?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Positions
            .AsNoTracking()
            .FirstOrDefaultAsync(position => position.Id == id, cancellationToken);
    }

    public async Task<Position?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Positions
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(position => position.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Position>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Positions
            .AsNoTracking()
            .OrderBy(position => position.HierarchicalLevel)
            .ThenBy(position => position.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Position>> GetDeletedAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Positions
            .IgnoreQueryFilters()
            .Where(position => position.IsDeleted)
            .AsNoTracking()
            .OrderBy(position => position.HierarchicalLevel)
            .ThenBy(position => position.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PositionQuestion>> GetQuestionsAsync(
        Guid positionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PositionQuestions
            .AsNoTracking()
            .Where(question => question.PositionId == positionId)
            .OrderBy(question => question.DisplayOrder)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceQuestionsAsync(
        Guid positionId,
        IReadOnlyList<PositionQuestion> questions,
        CancellationToken cancellationToken = default)
    {
        var existing = await _context.PositionQuestions
            .Where(question => question.PositionId == positionId)
            .ToListAsync(cancellationToken);
        _context.PositionQuestions.RemoveRange(existing);
        foreach (var question in questions)
        {
            if (question.PositionId != positionId)
                throw new InvalidOperationException("Question does not belong to the position.");
            await _context.PositionQuestions.AddAsync(question, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddAsync(Position position, CancellationToken cancellationToken = default)
    {
        await _context.Positions.AddAsync(position, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Position position, CancellationToken cancellationToken = default)
    {
        _context.Positions.Update(position);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var position = await _context.Positions
            .FirstOrDefaultAsync(position => position.Id == id, cancellationToken);
        if (position != null)
        {
            _context.Positions.Remove(position);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
