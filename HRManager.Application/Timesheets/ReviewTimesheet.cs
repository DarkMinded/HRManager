using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Timesheets;

public sealed class ApproveTimesheetCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.TimesheetsExecute;
    public string AuditAction => "timesheets.approve";
    public string EntityType => "Timesheet";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddIdError(errors, Id, "Timesheet");
        return errors;
    }
}

public sealed class RejectTimesheetCommand
    : IRequest<Result>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public Guid Id { get; set; }

    public string PermissionKey => PermissionCatalog.TimesheetsExecute;
    public string AuditAction => "timesheets.reject";
    public string EntityType => "Timesheet";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddIdError(errors, Id, "Timesheet");
        return errors;
    }
}

public abstract class TimesheetReviewHandlerBase
{
    private readonly ITimesheetRepository _repository;
    private readonly ITimesheetStatusRepository _statusRepository;

    protected TimesheetReviewHandlerBase(
        ITimesheetRepository repository,
        ITimesheetStatusRepository statusRepository)
    {
        _repository = repository;
        _statusRepository = statusRepository;
    }

    protected async Task<Result> ReviewAsync(
        Guid id,
        string targetStatusName,
        CancellationToken cancellationToken)
    {
        var timesheet = await _repository.GetByIdAsync(id, cancellationToken);
        if (timesheet is null)
            return Result.NotFound("Timesheet not found.");

        if (!string.Equals(timesheet.Status.Name, TimesheetStatusCatalog.Submitted, StringComparison.Ordinal))
            return Result.Failure(new ResultError(ResultErrorType.Conflict, "Only submitted timesheets can be reviewed."));

        var targetStatus = await _statusRepository.GetByNameAsync(targetStatusName, cancellationToken)
            ?? throw new InvalidOperationException($"Timesheet status '{targetStatusName}' is not configured.");
        timesheet.ChangeStatus(targetStatus);
        await _repository.UpdateAsync(timesheet, cancellationToken);
        return Result.Success();
    }
}

public sealed class ApproveTimesheetHandler
    : TimesheetReviewHandlerBase, IRequestHandler<ApproveTimesheetCommand, Result>
{
    public ApproveTimesheetHandler(
        ITimesheetRepository repository,
        ITimesheetStatusRepository statusRepository)
        : base(repository, statusRepository)
    {
    }

    public Task<Result> Handle(ApproveTimesheetCommand request, CancellationToken cancellationToken) =>
        ReviewAsync(request.Id, TimesheetStatusCatalog.Approved, cancellationToken);
}

public sealed class RejectTimesheetHandler
    : TimesheetReviewHandlerBase, IRequestHandler<RejectTimesheetCommand, Result>
{
    public RejectTimesheetHandler(
        ITimesheetRepository repository,
        ITimesheetStatusRepository statusRepository)
        : base(repository, statusRepository)
    {
    }

    public Task<Result> Handle(RejectTimesheetCommand request, CancellationToken cancellationToken) =>
        ReviewAsync(request.Id, TimesheetStatusCatalog.Rejected, cancellationToken);
}
