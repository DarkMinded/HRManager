using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class TimesheetEntry : Entity
{
    [ExcludeFromCodeCoverage]
    private TimesheetEntry()
    {
    }

    public TimesheetEntry(Timesheet timesheet, DateTime workDate, decimal hours, string description)
    {
        ArgumentNullException.ThrowIfNull(timesheet);

        Timesheet = timesheet;
        TimesheetId = timesheet.Id;
        ChangeWorkDate(workDate);
        ChangeHours(hours);
        ChangeDescription(description);
    }

    public Guid TimesheetId { get; private set; }
    public Timesheet Timesheet { get; private set; } = null!;
    public DateTime WorkDate { get; private set; }
    public decimal Hours { get; private set; }
    public string Description { get; private set; } = string.Empty;

    public void ChangeWorkDate(DateTime workDate)
    {
        var normalized = NormalizeUtc(workDate.Date);
        if (normalized < Timesheet.WeekStartDate || normalized >= Timesheet.WeekStartDate.AddDays(7))
            throw new ArgumentException("Work date must fall within the timesheet week.", nameof(workDate));

        WorkDate = normalized;
    }

    public void ChangeHours(decimal hours)
    {
        if (hours <= 0m || hours > 24m)
            throw new ArgumentOutOfRangeException(nameof(hours), "Hours must be greater than 0 and at most 24.");

        Hours = hours;
    }

    public void ChangeDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Timesheet entry description is required.", nameof(description));

        Description = description.Trim();
    }
}
