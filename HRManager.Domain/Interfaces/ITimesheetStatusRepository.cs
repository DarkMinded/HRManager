using HRManager.Domain.Entities;

namespace HRManager.Domain.Interfaces;

public interface ITimesheetStatusRepository
{
    Task<TimesheetStatus?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
}
