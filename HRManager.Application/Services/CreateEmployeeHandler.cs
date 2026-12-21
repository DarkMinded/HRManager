using HRManager.Application.Commands;
using HRManager.Application.Common;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Services;

public class CreateEmployeeHandler : IRequestHandler<CreateEmployeeCommand, Result>
{
    private readonly IEmployeeRepository _repository;

    public CreateEmployeeHandler(IEmployeeRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
            return Result.Failure(errors);

        var employee = new Employee(request.Name, request.BirthDate);
        await _repository.AddAsync(employee, cancellationToken);
        return Result.Success();
    }
}
