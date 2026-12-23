using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class Timesheet : Entity
{
    [ExcludeFromCodeCoverage]
    private Timesheet()
    {
    }

    public Timesheet(Guid userId, DateTime weekStartDate, TimesheetStatus status)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User identifier is required.", nameof(userId));

        if (weekStartDate.DayOfWeek != DayOfWeek.Monday)
            throw new ArgumentException("Timesheet week must start on Monday.", nameof(weekStartDate));

        ArgumentNullException.ThrowIfNull(status);

        UserId = userId;
        WeekStartDate = NormalizeUtc(weekStartDate.Date);
        Status = status;
        StatusId = status.Id;
    }

    public Guid UserId { get; private set; }
    public DateTime WeekStartDate { get; private set; }
    public TimesheetStatus Status { get; private set; } = null!;
    public Guid StatusId { get; private set; }
    public ICollection<TimesheetEntry> Entries { get; private set; } = [];

    public TimesheetEntry AddEntry(DateTime workDate, decimal hours, string description)
    {
        var entry = new TimesheetEntry(this, workDate, hours, description);
        Entries.Add(entry);
        return entry;
    }

    public bool RemoveEntry(Guid entryId)
    {
        var entry = Entries.FirstOrDefault(item => item.Id == entryId);
        if (entry is null)
            return false;

        Entries.Remove(entry);
        return true;
    }

    public void ChangeStatus(TimesheetStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        Status = status;
        StatusId = status.Id;
    }
}
