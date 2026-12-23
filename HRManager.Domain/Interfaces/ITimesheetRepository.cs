using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public sealed record TimesheetWithUser(Timesheet Timesheet, string UserName);

public interface ITimesheetRepository
{
    Task<Timesheet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Timesheet?> GetByUserAndWeekAsync(Guid userId, DateTime weekStart, CancellationToken cancellationToken = default);
    Task<Timesheet?> GetByUserAndWeekReadOnlyAsync(Guid userId, DateTime weekStart, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TimesheetWithUser>> GetSubmittedAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Timesheet timesheet, CancellationToken cancellationToken = default);
    Task UpdateAsync(Timesheet timesheet, CancellationToken cancellationToken = default);
}
