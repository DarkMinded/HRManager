using HRManager.Application.Commands;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;

namespace HRManager.Application.Services;

public class CreateEmployeeHandler
{
    private readonly IEmployeeRepository _repository;

    public CreateEmployeeHandler(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    public async Task<(bool success, List<string> errors)> HandleAsync(CreateEmployeeCommand command)
    {
        if (!command.IsValid(out var errors))
            return (false, errors);

        var employee = new Employee(command.Name, command.BirthDate);

        await _repository.AddAsync(employee);
        return (true, []);
    }
}
