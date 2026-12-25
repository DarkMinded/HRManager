using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public sealed class RecruitmentLookupRepository : IRecruitmentLookupRepository
{
    private readonly AppDbContext _context;

    public RecruitmentLookupRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<JobRequestStatus?> GetJobRequestStatusAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _context.JobRequestStatuses
            .FirstOrDefaultAsync(status => status.Name == name, cancellationToken);
    }

    public async Task<PositionApplicationStatus?> GetPositionApplicationStatusAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _context.PositionApplicationStatuses
            .FirstOrDefaultAsync(status => status.Name == name, cancellationToken);
    }
}
