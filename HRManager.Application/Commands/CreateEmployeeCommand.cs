using HRManager.Application.Common;
using HRManager.Application.Security;
using MediatR;

namespace HRManager.Application.Commands;

public class CreateEmployeeCommand : IRequest<Result>, IValidatable, IRequirePermission, IAuditedRequest, ITransactionalRequest
{
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }

    public string PermissionKey => PermissionCatalog.EmployeesWrite;
    public string AuditAction => "employees.create";
    public string EntityType => "Employee";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();

        if (string.IsNullOrWhiteSpace(Name))
            errors.Add(new ResultError(ResultErrorType.Validation, "Name is required."));

        if (DateOnly.FromDateTime(BirthDate) > DateOnly.FromDateTime(utcNow))
            errors.Add(new ResultError(ResultErrorType.Validation, "Birth date cannot be in the future."));

        return errors;
    }
}
