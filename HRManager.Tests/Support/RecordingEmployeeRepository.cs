using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class RecordingEmployeeRepository : IEmployeeRepository
{
    public List<Employee> Added { get; } = [];

    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<Employee?>(null);

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Employee>>([]);

    public Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        Added.Add(employee);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Employee employee, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
