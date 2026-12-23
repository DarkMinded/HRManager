using HRManager.Application.Common;
using HRManager.Application.Security;
using HRManager.Application.Timesheets;
using HRManager.Domain.Entities;
using HRManager.Tests.Support;

namespace HRManager.Tests.Unit.Application;

[Trait("Category", "Unit")]
public class TimesheetHandlersTests
{
    private static readonly DateTime WeekStart = new(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void TimesheetValidationRejectsInvalidWeekAndEntryValues()
    {
        var errors = new List<ResultError>();
        TimesheetValidation.AddWeekStartErrors(errors, WeekStart);
        Assert.Empty(errors);

        TimesheetValidation.AddWeekStartErrors(errors, WeekStart.AddDays(1));
        TimesheetValidation.AddIdError(errors, Guid.Empty, "Timesheet");
        TimesheetValidation.AddIdError(errors, Guid.NewGuid(), "Timesheet");
        TimesheetValidation.AddEntryErrors(errors, default, 0m, " ");

        Assert.Equal(
            [
                "Timesheet week must start on Monday.",
                "Timesheet identifier is required.",
                "Work date is required.",
                "Hours must be greater than 0 and at most 24.",
                "Entry description is required."
            ],
            errors.Select(error => error.Message));

        var validErrors = new List<ResultError>();
        TimesheetValidation.AddWeekStartErrors(validErrors, WeekStart);
        TimesheetValidation.AddIdError(validErrors, Guid.NewGuid(), "Timesheet");
        TimesheetValidation.AddEntryErrors(validErrors, WeekStart, 7.5m, "Development");
        Assert.Empty(validErrors);

        var tooManyHours = new List<ResultError>();
        TimesheetValidation.AddEntryErrors(tooManyHours, WeekStart, 25m, "Development");
        Assert.Equal(["Hours must be greater than 0 and at most 24."], tooManyHours.Select(error => error.Message));
    }

    [Fact]
    public async Task GetTimesheetReturnsCurrentUserTimesheetOrNotFound()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsRead);
        var draft = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Draft);
        var timesheet = new Timesheet(userId, WeekStart, draft);
        timesheet.AddEntry(WeekStart, 8m, "Development");
        host.Timesheets.Items.Add(timesheet);

        var found = await host.Mediator.Send(
            new GetTimesheetQuery { WeekStart = WeekStart },
            TestContext.Current.CancellationToken);
        Assert.True(found.IsSuccess);
        Assert.Equal(timesheet.Id, found.Value!.Id);
        Assert.Equal(WeekStart, found.Value.WeekStart);
        Assert.Equal(TimesheetStatusCatalog.Draft, found.Value.Status);
        Assert.Equal(8m, found.Value.TotalHours);
        Assert.Equal("Development", Assert.Single(found.Value.Entries).Description);

        var missing = await host.Mediator.Send(
            new GetTimesheetQuery { WeekStart = WeekStart.AddDays(7) },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var invalid = await host.Mediator.Send(
            new GetTimesheetQuery { WeekStart = WeekStart.AddDays(1) },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new GetTimesheetQuery { WeekStart = WeekStart },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);
    }

    [Fact]
    public async Task CreateTimesheetCreatesDraftAndRejectsDuplicateOrInvalid()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsWrite);

        var created = await host.Mediator.Send(
            new CreateTimesheetCommand { WeekStart = WeekStart.AddHours(12) },
            TestContext.Current.CancellationToken);
        Assert.True(created.IsSuccess);
        var timesheet = Assert.Single(host.Timesheets.Items);
        Assert.Equal(created.Value, timesheet.Id);
        Assert.Equal(userId, timesheet.UserId);
        Assert.Equal(WeekStart, timesheet.WeekStartDate);
        Assert.Equal(TimesheetStatusCatalog.Draft, timesheet.Status.Name);
        Assert.Equal("timesheets.create", Assert.Single(host.Audit.Entries).Action);

        var duplicate = await host.Mediator.Send(
            new CreateTimesheetCommand { WeekStart = WeekStart },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(duplicate.Errors).Type);

        var invalid = await host.Mediator.Send(
            new CreateTimesheetCommand { WeekStart = WeekStart.AddDays(1) },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new CreateTimesheetCommand { WeekStart = WeekStart.AddDays(7) },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);

        host.CurrentUser.UserId = Guid.NewGuid();
        host.CurrentUser.UserName = "other@example.com";
        host.Permissions.Grant(host.CurrentUser.UserId.Value, PermissionCatalog.TimesheetsWrite);
        host.TimesheetStatuses.Items.RemoveAll(status => status.Name == TimesheetStatusCatalog.Draft);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(
                new CreateTimesheetCommand { WeekStart = WeekStart.AddDays(7) },
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AddAndDeleteEntryValidateOwnershipDraftStatusAndWeek()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsWrite);
        var draft = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Draft);
        var timesheet = new Timesheet(userId, WeekStart, draft);
        host.Timesheets.Items.Add(timesheet);

        var added = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = timesheet.Id,
                WorkDate = WeekStart.AddDays(1),
                Hours = 8m,
                Description = " Development "
            },
            TestContext.Current.CancellationToken);
        Assert.True(added.IsSuccess);
        var entry = Assert.Single(timesheet.Entries);
        Assert.Equal(added.Value, entry.Id);
        Assert.Equal("Development", entry.Description);
        Assert.Equal("timesheets.entries.create", host.Audit.Entries[^1].Action);

        var invalidAdd = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = Guid.Empty,
                WorkDate = default,
                Hours = 0m,
                Description = ""
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(4, invalidAdd.Errors.Count);

        var outOfWeek = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = timesheet.Id,
                WorkDate = WeekStart.AddDays(7),
                Hours = 1m,
                Description = "Too late"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Work date must fall within the timesheet week.", Assert.Single(outOfWeek.Errors).Message);

        var beforeWeek = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = timesheet.Id,
                WorkDate = WeekStart.AddDays(-1),
                Hours = 1m,
                Description = "Too early"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal("Work date must fall within the timesheet week.", Assert.Single(beforeWeek.Errors).Message);

        host.CurrentUser.UserId = Guid.NewGuid();
        host.Permissions.Grant(host.CurrentUser.UserId.Value, PermissionCatalog.TimesheetsWrite);
        var notOwner = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = timesheet.Id,
                WorkDate = WeekStart,
                Hours = 1m,
                Description = "Not mine"
            },
            TestContext.Current.CancellationToken);
        Assert.True(notOwner.IsForbidden);

        host.CurrentUser.UserId = userId;
        var missingTimesheet = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = Guid.NewGuid(),
                WorkDate = WeekStart,
                Hours = 1m,
                Description = "Missing"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingTimesheet.Errors).Type);

        var deleted = await host.Mediator.Send(
            new DeleteTimesheetEntryCommand { TimesheetId = timesheet.Id, EntryId = entry.Id },
            TestContext.Current.CancellationToken);
        Assert.True(deleted.IsSuccess);
        Assert.Empty(timesheet.Entries);
        Assert.Equal("timesheets.entries.delete", host.Audit.Entries[^1].Action);

        var invalidDelete = await host.Mediator.Send(
            new DeleteTimesheetEntryCommand { TimesheetId = Guid.Empty, EntryId = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(2, invalidDelete.Errors.Count);

        var missingEntry = await host.Mediator.Send(
            new DeleteTimesheetEntryCommand { TimesheetId = timesheet.Id, EntryId = entry.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingEntry.Errors).Type);

        timesheet.ChangeStatus(host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Submitted));
        var notDraftAdd = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = timesheet.Id,
                WorkDate = WeekStart,
                Hours = 1m,
                Description = "Locked"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(notDraftAdd.Errors).Type);
        var notDraftDelete = await host.Mediator.Send(
            new DeleteTimesheetEntryCommand { TimesheetId = timesheet.Id, EntryId = entry.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(notDraftDelete.Errors).Type);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new AddTimesheetEntryCommand
            {
                TimesheetId = timesheet.Id,
                WorkDate = WeekStart,
                Hours = 1m,
                Description = "Anonymous"
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);

        host.CurrentUser.UserId = Guid.NewGuid();
        host.Permissions.Grant(host.CurrentUser.UserId.Value, PermissionCatalog.TimesheetsWrite);
        var missingForDelete = await host.Mediator.Send(
            new DeleteTimesheetEntryCommand { TimesheetId = Guid.NewGuid(), EntryId = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missingForDelete.Errors).Type);
        var missingForNotOwnerDelete = await host.Mediator.Send(
            new DeleteTimesheetEntryCommand { TimesheetId = timesheet.Id, EntryId = entry.Id },
            TestContext.Current.CancellationToken);
        Assert.True(missingForNotOwnerDelete.IsForbidden);
    }

    [Fact]
    public async Task SubmitTimesheetRequiresDraftWithEntriesAndOwnership()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsWrite);
        var draft = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Draft);
        var timesheet = new Timesheet(userId, WeekStart, draft);
        host.Timesheets.Items.Add(timesheet);

        var empty = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = timesheet.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal("Timesheet must have at least one entry before submission.", Assert.Single(empty.Errors).Message);

        timesheet.AddEntry(WeekStart, 8m, "Development");
        var submitted = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = timesheet.Id },
            TestContext.Current.CancellationToken);
        Assert.True(submitted.IsSuccess);
        Assert.Equal(TimesheetStatusCatalog.Submitted, timesheet.Status.Name);
        Assert.Equal("timesheets.submit", host.Audit.Entries[^1].Action);

        var alreadySubmitted = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = timesheet.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(alreadySubmitted.Errors).Type);

        var missing = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var invalid = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);

        host.CurrentUser.UserId = Guid.NewGuid();
        host.Permissions.Grant(host.CurrentUser.UserId.Value, PermissionCatalog.TimesheetsWrite);
        var draft2 = new Timesheet(userId, WeekStart.AddDays(7), draft);
        draft2.AddEntry(WeekStart.AddDays(7), 8m, "Development");
        host.Timesheets.Items.Add(draft2);
        var notOwner = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = draft2.Id },
            TestContext.Current.CancellationToken);
        Assert.True(notOwner.IsForbidden);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new SubmitTimesheetCommand { Id = draft2.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);

        host.CurrentUser.UserId = userId;
        host.CurrentUser.UserName = "test-user@example.com";
        var missingStatus = new Timesheet(userId, WeekStart.AddDays(28), draft);
        missingStatus.AddEntry(WeekStart.AddDays(28), 8m, "Development");
        host.Timesheets.Items.Add(missingStatus);
        host.TimesheetStatuses.Items.RemoveAll(status => status.Name == TimesheetStatusCatalog.Submitted);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(
                new SubmitTimesheetCommand { Id = missingStatus.Id },
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetSubmittedTimesheetsRequiresExecutePermissionAndReturnsUserDetails()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsExecute);
        var submitted = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Submitted);
        var draft = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Draft);
        var submittedTimesheet = new Timesheet(userId, WeekStart, submitted);
        submittedTimesheet.AddEntry(WeekStart.AddDays(1), 7.5m, "Development");
        host.Timesheets.Items.Add(submittedTimesheet);
        host.Timesheets.Items.Add(new Timesheet(userId, WeekStart.AddDays(7), draft));

        var result = await host.Mediator.Send(
            new GetSubmittedTimesheetsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value!);
        Assert.Equal(submittedTimesheet.Id, item.Id);
        Assert.Equal(userId, item.UserId);
        Assert.Equal("user@example.com", item.UserName);
        Assert.Equal(WeekStart, item.WeekStart);
        Assert.Equal(TimesheetStatusCatalog.Submitted, item.Status);
        Assert.Equal(7.5m, item.TotalHours);
        Assert.Equal("Development", Assert.Single(item.Entries).Description);

        host.Permissions.Grant(userId, PermissionCatalog.TimesheetsRead);
        host.CurrentUser.UserId = Guid.NewGuid();
        host.CurrentUser.UserName = "other@example.com";
        var forbidden = await host.Mediator.Send(
            new GetSubmittedTimesheetsQuery(),
            TestContext.Current.CancellationToken);
        Assert.True(forbidden.IsForbidden);

        host.CurrentUser.UserId = null;
        host.CurrentUser.UserName = null;
        var anonymous = await host.Mediator.Send(
            new GetSubmittedTimesheetsQuery(),
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Unauthorized, Assert.Single(anonymous.Errors).Type);
    }

    [Fact]
    public async Task ReviewTimesheetApprovesOrRejectsSubmittedOnly()
    {
        using var host = new TestApplicationHost();
        var userId = host.Authorize(PermissionCatalog.TimesheetsExecute);
        var submitted = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Submitted);
        var draft = host.TimesheetStatuses.Items.Single(status => status.Name == TimesheetStatusCatalog.Draft);
        var approved = new Timesheet(userId, WeekStart, submitted);
        var rejected = new Timesheet(userId, WeekStart.AddDays(7), submitted);
        var stillDraft = new Timesheet(userId, WeekStart.AddDays(14), draft);
        host.Timesheets.Items.AddRange([approved, rejected, stillDraft]);

        var approval = await host.Mediator.Send(
            new ApproveTimesheetCommand { Id = approved.Id },
            TestContext.Current.CancellationToken);
        Assert.True(approval.IsSuccess);
        Assert.Equal(TimesheetStatusCatalog.Approved, approved.Status.Name);
        Assert.Equal("timesheets.approve", host.Audit.Entries[^1].Action);

        var rejection = await host.Mediator.Send(
            new RejectTimesheetCommand { Id = rejected.Id },
            TestContext.Current.CancellationToken);
        Assert.True(rejection.IsSuccess);
        Assert.Equal(TimesheetStatusCatalog.Rejected, rejected.Status.Name);
        Assert.Equal("timesheets.reject", host.Audit.Entries[^1].Action);

        var repeat = await host.Mediator.Send(
            new ApproveTimesheetCommand { Id = approved.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(repeat.Errors).Type);

        var notSubmitted = await host.Mediator.Send(
            new RejectTimesheetCommand { Id = stillDraft.Id },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Conflict, Assert.Single(notSubmitted.Errors).Type);

        var missing = await host.Mediator.Send(
            new ApproveTimesheetCommand { Id = Guid.NewGuid() },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.NotFound, Assert.Single(missing.Errors).Type);

        var invalid = await host.Mediator.Send(
            new ApproveTimesheetCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalid.Errors).Type);
        var invalidReject = await host.Mediator.Send(
            new RejectTimesheetCommand { Id = Guid.Empty },
            TestContext.Current.CancellationToken);
        Assert.Equal(ResultErrorType.Validation, Assert.Single(invalidReject.Errors).Type);

        host.TimesheetStatuses.Items.RemoveAll(status => status.Name == TimesheetStatusCatalog.Approved);
        var anotherSubmitted = new Timesheet(userId, WeekStart.AddDays(21), submitted);
        host.Timesheets.Items.Add(anotherSubmitted);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => host.Mediator.Send(
                new ApproveTimesheetCommand { Id = anotherSubmitted.Id },
                TestContext.Current.CancellationToken));
    }
}
