using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Domain.Interfaces;
using MediatR;

namespace HRManager.Application.Timesheets;

public sealed class GetSubmittedTimesheetsQuery
    : IRequest<Result<IReadOnlyList<SubmittedTimesheetDto>>>, IRequirePermission
{
    public string PermissionKey => PermissionCatalog.TimesheetsExecute;
}

public sealed class GetSubmittedTimesheetsHandler
    : IRequestHandler<GetSubmittedTimesheetsQuery, Result<IReadOnlyList<SubmittedTimesheetDto>>>
{
    private readonly ITimesheetRepository _repository;

    public GetSubmittedTimesheetsHandler(ITimesheetRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<IReadOnlyList<SubmittedTimesheetDto>>> Handle(
        GetSubmittedTimesheetsQuery request,
        CancellationToken cancellationToken)
    {
        var timesheets = await _repository.GetSubmittedAsync(cancellationToken);
        var items = timesheets
            .Select(item =>
            {
                var dto = item.Timesheet.ToDto();
                return new SubmittedTimesheetDto(
                    dto.Id,
                    item.Timesheet.UserId,
                    item.UserName,
                    dto.WeekStart,
                    dto.Status,
                    dto.Entries);
            })
            .ToList();
        return Result.Success<IReadOnlyList<SubmittedTimesheetDto>>(items);
    }
}
