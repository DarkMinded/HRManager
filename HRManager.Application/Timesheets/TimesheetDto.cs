using HRManager.Application.Common;
using HRManager.Domain.Entities;

namespace HRManager.Application.Timesheets;

public sealed record TimesheetEntryDto(Guid Id, DateTime WorkDate, decimal Hours, string Description);

public sealed record TimesheetDto(
    Guid Id,
    DateTime WeekStart,
    string Status,
    IReadOnlyList<TimesheetEntryDto> Entries)
{
    public decimal TotalHours => Entries.Sum(entry => entry.Hours);
}

public sealed record SubmittedTimesheetDto(
    Guid Id,
    Guid UserId,
    string UserName,
    DateTime WeekStart,
    string Status,
    IReadOnlyList<TimesheetEntryDto> Entries)
{
    public decimal TotalHours => Entries.Sum(entry => entry.Hours);
}

internal static class TimesheetMappings
{
    public static TimesheetDto ToDto(this Timesheet timesheet) =>
        new(
            timesheet.Id,
            timesheet.WeekStartDate,
            timesheet.Status.Name,
            timesheet.Entries
                .OrderBy(entry => entry.WorkDate)
                .ThenBy(entry => entry.CreatedAtUtc)
                .Select(entry => new TimesheetEntryDto(
                    entry.Id,
                    entry.WorkDate,
                    entry.Hours,
                    entry.Description))
                .ToList());
}

public static class TimesheetValidation
{
    public static void AddWeekStartErrors(List<ResultError> errors, DateTime weekStart)
    {
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
            errors.Add(new ResultError(ResultErrorType.Validation, "Timesheet week must start on Monday."));
    }

    public static void AddIdError(List<ResultError> errors, Guid id, string label)
    {
        if (id == Guid.Empty)
            errors.Add(new ResultError(ResultErrorType.Validation, $"{label} identifier is required."));
    }

    public static void AddEntryErrors(
        List<ResultError> errors,
        DateTime workDate,
        decimal hours,
        string? description)
    {
        if (workDate == default)
            errors.Add(new ResultError(ResultErrorType.Validation, "Work date is required."));

        if (hours <= 0m || hours > 24m)
            errors.Add(new ResultError(ResultErrorType.Validation, "Hours must be greater than 0 and at most 24."));

        if (string.IsNullOrWhiteSpace(description))
            errors.Add(new ResultError(ResultErrorType.Validation, "Entry description is required."));
    }
}
