using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public sealed class JobRequestRepository : IJobRequestRepository
{
    private readonly AppDbContext _context;

    public JobRequestRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<JobRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.JobRequests
            .Include(request => request.Status)
            .FirstOrDefaultAsync(request => request.Id == id, cancellationToken);
    }

    public async Task<JobRequest?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.JobRequests
            .AsNoTracking()
            .Include(request => request.Status)
            .FirstOrDefaultAsync(request => request.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<JobRequest>> GetAllReadOnlyAsync(CancellationToken cancellationToken = default)
    {
        return await _context.JobRequests
            .AsNoTracking()
            .Include(request => request.Status)
            .OrderByDescending(request => request.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(JobRequest jobRequest, CancellationToken cancellationToken = default)
    {
        await _context.JobRequests.AddAsync(jobRequest, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(JobRequest jobRequest, CancellationToken cancellationToken = default)
    {
        var entry = _context.Entry(jobRequest);
        if (entry.State == EntityState.Detached)
            entry.State = EntityState.Modified;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
