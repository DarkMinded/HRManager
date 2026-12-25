using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public sealed class PositionApplicationRepository : IPositionApplicationRepository
{
    private readonly AppDbContext _context;

    public PositionApplicationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PositionApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.PositionApplications
            .Include(application => application.Status)
            .Include(application => application.Answers)
            .FirstOrDefaultAsync(application => application.Id == id, cancellationToken);
    }

    public async Task<PositionApplication?> GetByIdReadOnlyAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.PositionApplications
            .AsNoTracking()
            .Include(application => application.Status)
            .Include(application => application.Answers)
            .FirstOrDefaultAsync(application => application.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<PositionApplicationWithPosition>> GetAllReadOnlyAsync(
        CancellationToken cancellationToken = default)
    {
        var applications = await _context.PositionApplications
            .AsNoTracking()
            .Include(application => application.Status)
            .Include(application => application.Answers)
            .OrderByDescending(application => application.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var positionIds = applications.Select(application => application.PositionId).Distinct().ToList();
        var positionNames = await _context.Positions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(position => positionIds.Contains(position.Id))
            .ToDictionaryAsync(position => position.Id, position => position.Name, cancellationToken);

        return applications
            .Select(application => new PositionApplicationWithPosition(
                application,
                positionNames.GetValueOrDefault(application.PositionId, string.Empty)))
            .ToList();
    }

    public async Task AddAsync(PositionApplication application, CancellationToken cancellationToken = default)
    {
        await _context.PositionApplications.AddAsync(application, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(PositionApplication application, CancellationToken cancellationToken = default)
    {
        var entry = _context.Entry(application);
        if (entry.State == EntityState.Detached)
            entry.State = EntityState.Modified;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
