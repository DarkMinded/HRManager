using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Timesheets;

public sealed class AddTimesheetEntryCommand
    : IRequest<Result<Guid>>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid TimesheetId { get; set; }
    public DateTime WorkDate { get; set; }
    public decimal Hours { get; set; }
    public string Description { get; set; } = string.Empty;

    public string PermissionKey => PermissionCatalog.TimesheetsWrite;
    public string AuditAction => "timesheets.entries.create";
    public string EntityType => "TimesheetEntry";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddIdError(errors, TimesheetId, "Timesheet");
        TimesheetValidation.AddEntryErrors(errors, WorkDate, Hours, Description);
        return errors;
    }
}

public sealed class AddTimesheetEntryHandler : IRequestHandler<AddTimesheetEntryCommand, Result<Guid>>
{
    private readonly ITimesheetRepository _repository;
    private readonly ICurrentUser _currentUser;

    public AddTimesheetEntryHandler(ITimesheetRepository repository, ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<Guid>> Handle(AddTimesheetEntryCommand request, CancellationToken cancellationToken)
    {
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;

        var timesheet = await _repository.GetByIdAsync(request.TimesheetId, cancellationToken);
        if (timesheet is null)
            return Result.Failure<Guid>(new ResultError(ResultErrorType.NotFound, "Timesheet not found."));

        if (timesheet.UserId != userId)
            return Result.Failure<Guid>(new ResultError(ResultErrorType.Forbidden, "You can only modify your own timesheet."));

        if (!string.Equals(timesheet.Status.Name, TimesheetStatusCatalog.Draft, StringComparison.Ordinal))
            return Result.Failure<Guid>(new ResultError(ResultErrorType.Conflict, "Only draft timesheets can be modified."));

        var workDate = request.WorkDate.Date;
        if (workDate < timesheet.WeekStartDate || workDate >= timesheet.WeekStartDate.AddDays(7))
        {
            return Result.ValidationFailure<Guid>(["Work date must fall within the timesheet week."]);
        }

        var entry = timesheet.AddEntry(workDate, request.Hours, request.Description);
        await _repository.UpdateAsync(timesheet, cancellationToken);
        return Result.Success(entry.Id);
    }
}

public sealed class DeleteTimesheetEntryCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid TimesheetId { get; set; }
    public Guid EntryId { get; set; }

    public string PermissionKey => PermissionCatalog.TimesheetsWrite;
    public string AuditAction => "timesheets.entries.delete";
    public string EntityType => "TimesheetEntry";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddIdError(errors, TimesheetId, "Timesheet");
        TimesheetValidation.AddIdError(errors, EntryId, "Entry");
        return errors;
    }
}

public sealed class DeleteTimesheetEntryHandler : IRequestHandler<DeleteTimesheetEntryCommand, Result>
{
    private readonly ITimesheetRepository _repository;
    private readonly ICurrentUser _currentUser;

    public DeleteTimesheetEntryHandler(ITimesheetRepository repository, ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(DeleteTimesheetEntryCommand request, CancellationToken cancellationToken)
    {
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;

        var timesheet = await _repository.GetByIdAsync(request.TimesheetId, cancellationToken);
        if (timesheet is null)
            return Result.NotFound("Timesheet not found.");

        if (timesheet.UserId != userId)
            return Result.Failure(new ResultError(ResultErrorType.Forbidden, "You can only modify your own timesheet."));

        if (!string.Equals(timesheet.Status.Name, TimesheetStatusCatalog.Draft, StringComparison.Ordinal))
            return Result.Failure(new ResultError(ResultErrorType.Conflict, "Only draft timesheets can be modified."));

        if (!timesheet.RemoveEntry(request.EntryId))
            return Result.NotFound("Timesheet entry not found.");

        await _repository.UpdateAsync(timesheet, cancellationToken);
        return Result.Success();
    }
}
