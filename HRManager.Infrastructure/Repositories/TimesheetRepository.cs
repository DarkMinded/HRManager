using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using HRManager.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace HRManager.Infrastructure.Repositories;

public class TimesheetStatusRepository : ITimesheetStatusRepository
{
    private readonly AppDbContext _context;

    public TimesheetStatusRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TimesheetStatus?> GetByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _context.TimesheetStatuses
            .FirstOrDefaultAsync(status => status.Name == name, cancellationToken);
    }
}

public class TimesheetRepository : ITimesheetRepository
{
    private readonly AppDbContext _context;

    public TimesheetRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Timesheet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Timesheets
            .Include(timesheet => timesheet.Status)
            .Include(timesheet => timesheet.Entries)
            .FirstOrDefaultAsync(timesheet => timesheet.Id == id, cancellationToken);
    }

    public async Task<Timesheet?> GetByUserAndWeekAsync(
        Guid userId,
        DateTime weekStart,
        CancellationToken cancellationToken = default)
    {
        var normalizedWeekStart = DateTime.SpecifyKind(weekStart.Date, DateTimeKind.Utc);
        return await _context.Timesheets
            .Include(timesheet => timesheet.Status)
            .Include(timesheet => timesheet.Entries)
            .FirstOrDefaultAsync(
                timesheet => timesheet.UserId == userId && timesheet.WeekStartDate == normalizedWeekStart,
                cancellationToken);
    }

    public async Task<Timesheet?> GetByUserAndWeekReadOnlyAsync(
        Guid userId,
        DateTime weekStart,
        CancellationToken cancellationToken = default)
    {
        var normalizedWeekStart = DateTime.SpecifyKind(weekStart.Date, DateTimeKind.Utc);
        return await _context.Timesheets
            .AsNoTracking()
            .Include(timesheet => timesheet.Status)
            .Include(timesheet => timesheet.Entries)
            .FirstOrDefaultAsync(
                timesheet => timesheet.UserId == userId && timesheet.WeekStartDate == normalizedWeekStart,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TimesheetWithUser>> GetSubmittedAsync(
        CancellationToken cancellationToken = default)
    {
        var timesheets = await _context.Timesheets
            .AsNoTracking()
            .Include(timesheet => timesheet.Status)
            .Include(timesheet => timesheet.Entries)
            .Where(timesheet => timesheet.Status.Name == TimesheetStatusCatalog.Submitted)
            .OrderBy(timesheet => timesheet.WeekStartDate)
            .ThenBy(timesheet => timesheet.UserId)
            .ToListAsync(cancellationToken);

        var userIds = timesheets.Select(timesheet => timesheet.UserId).Distinct().ToList();
        var userNames = await _context.Users
            .AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(
                user => user.Id,
                user => user.Email!,
                cancellationToken);

        return timesheets
            .Select(timesheet => new TimesheetWithUser(
                timesheet,
                userNames.GetValueOrDefault(timesheet.UserId, timesheet.UserId.ToString())))
            .ToList();
    }

    public async Task AddAsync(Timesheet timesheet, CancellationToken cancellationToken = default)
    {
        await _context.Timesheets.AddAsync(timesheet, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Timesheet timesheet, CancellationToken cancellationToken = default)
    {
        var entry = _context.Entry(timesheet);
        if (entry.State == EntityState.Detached)
            entry.State = EntityState.Modified;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
