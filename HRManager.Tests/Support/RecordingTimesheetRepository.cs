using HRManager.Application.Common;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class RecordingTimesheetStatusRepository : ITimesheetStatusRepository
{
    public List<TimesheetStatus> Items { get; } =
        TimesheetStatusCatalog.All.Select(name => new TimesheetStatus(name)).ToList();

    public Task<TimesheetStatus?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(status => string.Equals(status.Name, name, StringComparison.Ordinal)));
}

internal sealed class RecordingTimesheetRepository : ITimesheetRepository
{
    public List<Timesheet> Items { get; } = [];

    public Task<Timesheet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(timesheet => timesheet.Id == id && !timesheet.IsDeleted));

    public Task<Timesheet?> GetByUserAndWeekAsync(
        Guid userId,
        DateTime weekStart,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(timesheet =>
            timesheet.UserId == userId
            && timesheet.WeekStartDate == weekStart.Date
            && !timesheet.IsDeleted));

    public Task<Timesheet?> GetByUserAndWeekReadOnlyAsync(
        Guid userId,
        DateTime weekStart,
        CancellationToken cancellationToken = default) =>
        GetByUserAndWeekAsync(userId, weekStart, cancellationToken);

    public Task<IReadOnlyList<TimesheetWithUser>> GetSubmittedAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TimesheetWithUser>>(
            Items
                .Where(timesheet => !timesheet.IsDeleted
                    && string.Equals(timesheet.Status.Name, TimesheetStatusCatalog.Submitted, StringComparison.Ordinal))
                .Select(timesheet => new TimesheetWithUser(timesheet, "user@example.com"))
                .ToList());

    public Task AddAsync(Timesheet timesheet, CancellationToken cancellationToken = default)
    {
        Items.Add(timesheet);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Timesheet timesheet, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
