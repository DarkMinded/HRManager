using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Entities;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Timesheets;

public sealed class CreateTimesheetCommand
    : IRequest<Result<Guid>>, IRequirePermission, IValidatable, IAuditedRequest, ITransactionalRequest
{
    public DateTime WeekStart { get; set; }

    public string PermissionKey => PermissionCatalog.TimesheetsWrite;
    public string AuditAction => "timesheets.create";
    public string EntityType => "Timesheet";

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddWeekStartErrors(errors, WeekStart);
        return errors;
    }
}

public sealed class CreateTimesheetHandler : IRequestHandler<CreateTimesheetCommand, Result<Guid>>
{
    private readonly ITimesheetRepository _repository;
    private readonly ITimesheetStatusRepository _statusRepository;
    private readonly ICurrentUser _currentUser;

    public CreateTimesheetHandler(
        ITimesheetRepository repository,
        ITimesheetStatusRepository statusRepository,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _statusRepository = statusRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<Guid>> Handle(CreateTimesheetCommand request, CancellationToken cancellationToken)
    {
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;

        var weekStart = request.WeekStart.Date;
        var existing = await _repository.GetByUserAndWeekAsync(userId, weekStart, cancellationToken);
        if (existing is not null)
            return Result.Failure<Guid>(new ResultError(ResultErrorType.Conflict, "Timesheet already exists for this week."));

        var draft = await _statusRepository.GetByNameAsync(TimesheetStatusCatalog.Draft, cancellationToken)
            ?? throw new InvalidOperationException($"Timesheet status '{TimesheetStatusCatalog.Draft}' is not configured.");
        var timesheet = new Timesheet(userId, weekStart, draft);
        await _repository.AddAsync(timesheet, cancellationToken);
        return Result.Success(timesheet.Id);
    }
}
