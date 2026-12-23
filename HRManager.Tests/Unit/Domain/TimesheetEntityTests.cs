using HRManager.Application.Common;
using HRManager.Domain.Entities;

namespace HRManager.Tests.Unit.Domain;

[Trait("Category", "Unit")]
public class TimesheetEntityTests
{
    private static readonly DateTime WeekStart = new(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TimesheetStatusNormalizesAndValidatesName()
    {
        var status = new TimesheetStatus(" Draft ");

        Assert.Equal("Draft", status.Name);
        Assert.Throws<ArgumentException>(() => new TimesheetStatus(" "));
        Assert.Throws<ArgumentException>(() => status.ChangeName(" "));

        status.ChangeName(" Submitted ");
        Assert.Equal("Submitted", status.Name);
    }

    [Fact]
    public void TimesheetValidatesUserWeekAndStatus()
    {
        var draft = new TimesheetStatus("Draft");
        var timesheet = new Timesheet(Guid.NewGuid(), WeekStart.AddHours(15), draft);

        Assert.Equal(WeekStart, timesheet.WeekStartDate);
        Assert.Equal(DateTimeKind.Utc, timesheet.WeekStartDate.Kind);
        Assert.Same(draft, timesheet.Status);
        Assert.Equal(draft.Id, timesheet.StatusId);
        Assert.Empty(timesheet.Entries);

        Assert.Throws<ArgumentException>(() => new Timesheet(Guid.Empty, WeekStart, draft));
        Assert.Throws<ArgumentException>(() => new Timesheet(Guid.NewGuid(), WeekStart.AddDays(1), draft));
        Assert.Throws<ArgumentNullException>(() => new Timesheet(Guid.NewGuid(), WeekStart, null!));
        Assert.Throws<ArgumentNullException>(() => timesheet.ChangeStatus(null!));

        var submitted = new TimesheetStatus("Submitted");
        timesheet.ChangeStatus(submitted);
        Assert.Same(submitted, timesheet.Status);
        Assert.Equal(submitted.Id, timesheet.StatusId);
    }

    [Fact]
    public void TimesheetManagesEntriesWithinItsWeek()
    {
        var timesheet = new Timesheet(Guid.NewGuid(), WeekStart, new TimesheetStatus("Draft"));

        var entry = timesheet.AddEntry(WeekStart.AddDays(2), 7.5m, " Development ");

        Assert.Single(timesheet.Entries);
        Assert.Same(timesheet, entry.Timesheet);
        Assert.Equal(timesheet.Id, entry.TimesheetId);
        Assert.Equal(WeekStart.AddDays(2), entry.WorkDate);
        Assert.Equal(7.5m, entry.Hours);
        Assert.Equal("Development", entry.Description);

        Assert.True(timesheet.RemoveEntry(entry.Id));
        Assert.Empty(timesheet.Entries);
        Assert.False(timesheet.RemoveEntry(entry.Id));
    }

    [Fact]
    public void TimesheetEntryValidatesFieldsAndChanges()
    {
        var timesheet = new Timesheet(Guid.NewGuid(), WeekStart, new TimesheetStatus("Draft"));

        Assert.Throws<ArgumentNullException>(() => new TimesheetEntry(null!, WeekStart, 1m, "Work"));
        var entry = new TimesheetEntry(timesheet, WeekStart, 1m, "Work");

        Assert.Throws<ArgumentException>(() => new TimesheetEntry(timesheet, WeekStart.AddDays(-1), 1m, "Work"));
        Assert.Throws<ArgumentException>(() => new TimesheetEntry(timesheet, WeekStart.AddDays(7), 1m, "Work"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimesheetEntry(timesheet, WeekStart, 0m, "Work"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TimesheetEntry(timesheet, WeekStart, 24.5m, "Work"));
        Assert.Throws<ArgumentException>(() => new TimesheetEntry(timesheet, WeekStart, 1m, " "));

        entry.ChangeWorkDate(WeekStart.AddDays(6).AddHours(14));
        entry.ChangeHours(24m);
        entry.ChangeDescription(" Review ");

        Assert.Equal(WeekStart.AddDays(6), entry.WorkDate);
        Assert.Equal(24m, entry.Hours);
        Assert.Equal("Review", entry.Description);
        Assert.Throws<ArgumentException>(() => entry.ChangeWorkDate(WeekStart.AddDays(7)));
        Assert.Throws<ArgumentOutOfRangeException>(() => entry.ChangeHours(-1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => entry.ChangeHours(24.01m));
        Assert.Throws<ArgumentException>(() => entry.ChangeDescription(""));
    }
}
