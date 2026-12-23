using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Timesheets;

public sealed class GetTimesheetQuery : IRequest<Result<TimesheetDto>>, IRequirePermission, IValidatable
{
    public DateTime WeekStart { get; set; }

    public string PermissionKey => PermissionCatalog.TimesheetsRead;

    public IReadOnlyList<ResultError> Validate(DateTime utcNow)
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddWeekStartErrors(errors, WeekStart);
        return errors;
    }
}

public sealed class GetTimesheetHandler : IRequestHandler<GetTimesheetQuery, Result<TimesheetDto>>
{
    private readonly ITimesheetRepository _repository;
    private readonly ICurrentUser _currentUser;

    public GetTimesheetHandler(ITimesheetRepository repository, ICurrentUser currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<Result<TimesheetDto>> Handle(GetTimesheetQuery request, CancellationToken cancellationToken)
    {
        var userId = (await _currentUser.GetCurrentUserAsync(cancellationToken)).UserId!.Value;

        var timesheet = await _repository.GetByUserAndWeekReadOnlyAsync(
            userId,
            request.WeekStart.Date,
            cancellationToken);
        return timesheet is null
            ? Result.Failure<TimesheetDto>(new ResultError(ResultErrorType.NotFound, "Timesheet not found."))
            : Result.Success(timesheet.ToDto());
    }
}
