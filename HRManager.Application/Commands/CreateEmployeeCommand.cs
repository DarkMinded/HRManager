using HRManager.Application.Common;
using HRManager.Application.Security;
using MediatR;

namespace HRManager.Application.Commands;

public class CreateEmployeeCommand : IRequest<Result>, IValidatable, IRequirePermission, IAuditedRequest
{
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }

    public string PermissionKey => PermissionCatalog.EmployeesWrite;
    public string AuditAction => "employees.create";
    public string EntityType => "Employee";

    public IReadOnlyList<ResultError> Validate()
    {
        var errors = new List<ResultError>();

        if (string.IsNullOrWhiteSpace(Name))
            errors.Add(new ResultError(ResultErrorType.Validation, "Name is required."));

        if (BirthDate > DateTime.Today)
            errors.Add(new ResultError(ResultErrorType.Validation, "Birth date cannot be in the future."));

        return errors;
    }

    public bool IsValid(out List<string> errors)
    {
        var validationErrors = Validate();
        errors = validationErrors.Select(error => error.Message).ToList();
        return errors.Count == 0;
    }
}
