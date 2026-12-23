using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Timesheets;

public sealed class SubmitTimesheetCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.TimesheetsWrite;
    public string AuditAction => "timesheets.submit";
    public string EntityType => "Timesheet";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddIdError(errors, Id, "Timesheet");
        return errors;
    }
}

public sealed class SubmitTimesheetHandler : IRequestHandler<SubmitTimesheetCommand, Result>
{
    private readonly ITimesheetRepository _repository;
    private readonly ITimesheetStatusRepository _statusRepository;
    private readonly ICurrentUser _currentUser;

    public SubmitTimesheetHandler(
        ITimesheetRepository repository,
        ITimesheetStatusRepository statusRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _statusRepository = statusRepository;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(SubmitTimesheetCommand request, CancellationToken cancellationToken)
    {
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;

        var timesheet = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (timesheet is null)
            return Result.NotFound("Timesheet not found.");

        if (timesheet.UserId != userId)
            return Result.Failure(new ResultError(ResultErrorType.Forbidden, "You can only modify your own timesheet."));

        if (!string.Equals(timesheet.Status.Name, TimesheetStatusCatalog.Draft, StringComparison.Ordinal))
            return Result.Failure(new ResultError(ResultErrorType.Conflict, "Only draft timesheets can be submitted."));

        if (timesheet.Entries.Count == 0)
            return Result.ValidationFailure(["Timesheet must have at least one entry before submission."]);

        var submitted = await _statusRepository.GetByNameAsync(TimesheetStatusCatalog.Submitted, cancellationToken)
            ?? throw new InvalidOperationException($"Timesheet status '{TimesheetStatusCatalog.Submitted}' is not configured.");
        timesheet.ChangeStatus(submitted);
        await _repository.UpdateAsync(timesheet, cancellationToken);
        return Result.Success();
    }
}
