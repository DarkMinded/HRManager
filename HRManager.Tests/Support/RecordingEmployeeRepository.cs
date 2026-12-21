using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Tests.Support;

internal sealed class RecordingEmployeeRepository : IEmployeeRepository
{
    public List<Employee> Added { get; } = [];

    public Task<Employee?> GetByIdAsync(long id) => Task.FromResult<Employee?>(null);

    public Task<IEnumerable<Employee>> GetAllAsync() => Task.FromResult<IEnumerable<Employee>>([]);

    public Task AddAsync(Employee employee)
    {
        Added.Add(employee);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Employee employee) => Task.CompletedTask;

    public Task RemoveAsync(long id) => Task.CompletedTask;
}
